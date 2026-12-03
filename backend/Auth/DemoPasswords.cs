using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Auth;

public static class DemoPasswords
{
    public const string Command = "--seed-lab11-passwords";

    public static async Task SetAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Учебные пароли можно задать только в среде Development.");

        var password = app.Configuration["Lab11:DemoPassword"];
        if (password is null || password.Trim().Length < 12 || password.Length > 128)
            throw new InvalidOperationException("Задайте Lab11__DemoPassword длиной от 12 до 128 символов.");

        string[] demoLogins = ["ivanova", "sokolova", "morozov", "volkov", "petrov"];
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var users = await db.Users.Where(user => demoLogins.Contains(user.Login)).ToListAsync();
        if (users.Count != demoLogins.Length)
            throw new InvalidOperationException("Сначала загрузите учебных пользователей из db/seed.sql.");

        foreach (var user in users)
            user.PasswordHash = hasher.HashPassword(user, password);
        await db.SaveChangesAsync();
        Console.WriteLine($"Учебные пароли заданы для {users.Count} пользователей.");
    }
}
