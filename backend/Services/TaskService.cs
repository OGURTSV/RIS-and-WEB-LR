using backend.Data;
using backend.Dtos;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

/// <summary>Правила процесса и сохранение задач в PostgreSQL.</summary>
public class TaskService(AppDbContext db) : ITaskService
{
    // Фиксированный аналитик до добавления входа. Логин одинаков в обоих учебных seed.
    private const string DemoAuthorLogin = "ivanova";

    public async Task<IReadOnlyList<TaskResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var tasks = await WithDetails().AsNoTracking().OrderBy(t => t.Id).ToListAsync(cancellationToken);
        return tasks.Select(ToResponse).ToList();
    }

    public async Task<TaskResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var task = await WithDetails().AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        return task is null ? null : ToResponse(task);
    }

    public async Task<TaskResult> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var accountId = request.ServiceAccountId!.Value;
        var account = await db.ServiceAccounts.FindAsync([accountId], cancellationToken);
        if (account is null)
            return TaskResult.Invalid("serviceAccountId", $"Учётная запись с id = {accountId} не найдена.");

        var author = await db.Users.SingleOrDefaultAsync(
            u => u.Login == DemoAuthorLogin && u.Role == UserRole.Analyst, cancellationToken);
        if (author is null)
            throw new InvalidOperationException("В учебной базе отсутствует аналитик ivanova. Выполните db/seed.sql.");

        var now = UtcNowForDatabase();
        var task = new RiskTask
        {
            // Номер SAR зависит от id, который выдаст PostgreSQL при вставке.
            Number = Guid.NewGuid().ToString("N")[..20],
            Title = request.Title!.Trim(),
            Description = request.Description!.Trim(),
            ServiceAccount = account,
            CreatedByUser = author,
            Status = RiskTaskStatus.New,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // Вставка и установка окончательного номера фиксируются одной транзакцией.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.RiskTasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        task.Number = $"SAR-{now.Year}-{task.Id:D4}";
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TaskResult.Ok(ToResponse(task));
    }

    public async Task<TaskResult> AssignAsync(int id, AssignTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await FindAsync(id, cancellationToken);
        if (task is null)
            return TaskResult.NotFound($"Задача с id = {id} не найдена.");

        if (request.DueDate is { } due && due < DateOnly.FromDateTime(DateTime.Today))
            return TaskResult.Invalid("dueDate", "Срок не может быть в прошлом.");

        var userId = request.AssigneeUserId!.Value;
        var user = await db.Users.FindAsync([userId], cancellationToken);
        if (user is null)
            return TaskResult.NotFound($"Пользователь с id = {userId} не найден.");

        if (task.Status != RiskTaskStatus.New)
            return TaskResult.Conflict($"Назначить исполнителя можно только задаче в статусе New, а у этой — {task.Status}.");
        if (user.Role != UserRole.SysAdmin)
            return TaskResult.Conflict("Исполнителем можно назначить только системного администратора (SysAdmin).");
        if (user.Id == task.CreatedByUserId)
            return TaskResult.Conflict("Автор задачи не может быть назначен её исполнителем.");

        task.AssigneeUser = user;
        task.DueDate = request.DueDate;
        task.UpdatedAt = UtcNowForDatabase();
        return await SaveUpdateAsync(task, cancellationToken);
    }

    public async Task<TaskResult> ChangeStatusAsync(
        int id, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        if (!Enum.GetNames<RiskTaskStatus>().Contains(request.Status))
            return TaskResult.Invalid("status", "Допустимые статусы: New, InProgress, Closed, Cancelled.");
        var newStatus = Enum.Parse<RiskTaskStatus>(request.Status!);

        var task = await FindAsync(id, cancellationToken);
        if (task is null)
            return TaskResult.NotFound($"Задача с id = {id} не найдена.");

        var from = task.Status;
        var allowed = (from, newStatus) switch
        {
            (RiskTaskStatus.New, RiskTaskStatus.InProgress) => true,
            (RiskTaskStatus.New, RiskTaskStatus.Cancelled) => true,
            (RiskTaskStatus.InProgress, RiskTaskStatus.Closed) => true,
            (RiskTaskStatus.InProgress, RiskTaskStatus.Cancelled) => true,
            _ => false,
        };
        if (!allowed)
            return TaskResult.Conflict($"Переход из статуса {from} в {newStatus} запрещён.");

        if (newStatus == RiskTaskStatus.InProgress && task.AssigneeUserId is null)
            return TaskResult.Conflict("Нельзя взять задачу в работу, пока не назначен исполнитель.");

        if (newStatus == RiskTaskStatus.Closed)
        {
            if (string.IsNullOrWhiteSpace(request.Result))
                return TaskResult.Invalid("result", "Чтобы закрыть задачу, опишите результат.");
            task.Result = request.Result.Trim();
        }

        task.Status = newStatus;
        task.UpdatedAt = UtcNowForDatabase();
        return await SaveUpdateAsync(task, cancellationToken);
    }

    // PostgreSQL хранит микросекунды. Ответ на запись совпадает с последующим чтением.
    private static DateTimeOffset UtcNowForDatabase()
    {
        var now = DateTimeOffset.UtcNow;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private IQueryable<RiskTask> WithDetails() =>
        db.RiskTasks.Include(t => t.ServiceAccount).Include(t => t.CreatedByUser).Include(t => t.AssigneeUser);

    private Task<RiskTask?> FindAsync(int id, CancellationToken cancellationToken) =>
        WithDetails().SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    private async Task<TaskResult> SaveUpdateAsync(RiskTask task, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return TaskResult.Ok(ToResponse(task));
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskResult.Conflict("Задача уже изменена другим запросом. Обновите данные и повторите действие.");
        }
    }

    private static TaskResponse ToResponse(RiskTask t) => new(
        Id: t.Id,
        Number: t.Number,
        Title: t.Title,
        Description: t.Description,
        Status: t.Status,
        ServiceAccountId: t.ServiceAccountId,
        ServiceAccountName: t.ServiceAccount.SamAccountName,
        CreatedByUserId: t.CreatedByUserId,
        CreatedByName: t.CreatedByUser.FullName,
        AssigneeUserId: t.AssigneeUserId,
        AssigneeName: t.AssigneeUser?.FullName,
        DueDate: t.DueDate,
        Result: t.Result,
        CreatedAt: t.CreatedAt,
        UpdatedAt: t.UpdatedAt);
}
