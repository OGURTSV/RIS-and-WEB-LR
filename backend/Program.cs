using System.Reflection;
using System.Text.Json.Serialization;
using backend.Auth;
using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;

var seedDemoPasswords = args.Contains(DemoPasswords.Command);
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != DemoPasswords.Command).ToArray());

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "RiskTasks.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = false;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

const string frontendCors = "Frontend";
var frontendOrigins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(frontendCors, policy => policy
        .WithOrigins(frontendOrigins)
        .WithMethods("GET", "POST", "PATCH")
        .WithHeaders("Content-Type")
        .AllowCredentials());
});
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ---- Регистрация сервисов (DI) ----

// Контроллеры из папки Controllers
builder.Services
    .AddControllers(options =>
    {
        // В ответе 400 поля называются как в JSON (title), а не как в C# (Title)
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    })
    .AddJsonOptions(options =>
    {
        // Статусы, роли и уровни риска — строками ("New", "High"), а не числами (0, 2)
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Ошибки в стандартном формате ProblemDetails (в том числе 500 — без подробностей)
builder.Services.AddProblemDetails();

// Описание API для Swagger: адреса берутся из контроллеров,
// пояснения — из комментариев /// в коде (файл backend.xml при сборке)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "ИС «Учёт и оценка рисков сервисных учётных записей AD» — API",
        Version = "v1",
        Description = "ЛР12: сквозная работа Vue, API и PostgreSQL.",
    });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

// Наши сервисы: контроллер просит интерфейс, ASP.NET Core подставляет реализацию.
// Singleton — один объект на всё время работы сервера.
builder.Services.AddSingleton<IAppInfoService, AppInfoService>();
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Задайте ConnectionStrings:Default локально. Команды приведены в README.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
var riskOptions = builder.Configuration.GetSection("RiskModel").Get<RiskModelOptions>()
    ?? throw new InvalidOperationException("Задайте настройки RiskModel в appsettings.json.");
builder.Services.AddSingleton<IRiskCalculator>(new RiskCalculator(riskOptions, TimeProvider.System));
// Scoped — сервисы используют один DbContext в пределах HTTP-запроса.
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IServiceAccountService, ServiceAccountService>();

var app = builder.Build();
if (seedDemoPasswords)
{
    await DemoPasswords.SetAsync(app);
    return;
}

// ---- Обработка запросов ----

// Любое необработанное исключение → 500 ProblemDetails без stack trace для клиента
// (подробности остаются только в логе сервера)
app.UseExceptionHandler();

// Swagger только в среде Development: http://localhost:5000/swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Корень http://localhost:5000/ сразу открывает Swagger (в списке адресов его нет)
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

// Обрабатываем CORS до проверки cookie и прав.
app.UseCors(frontendCors);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
