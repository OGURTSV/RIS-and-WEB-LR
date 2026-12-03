using backend.Auth;
using backend.Dtos;
using backend.Models;

namespace backend.Services;

/// <summary>Правила процесса для задач: создание, чтение, назначение, смена статуса.</summary>
public interface ITaskService
{
    Task<IReadOnlyList<TaskResponse>> GetAllAsync(
        CurrentUser actor, RiskTaskStatus? status, bool overdue, CancellationToken cancellationToken);
    Task<TaskResult> GetByIdAsync(int id, CurrentUser actor, CancellationToken cancellationToken);
    Task<TaskResult> CreateAsync(CreateTaskRequest request, CurrentUser actor, CancellationToken cancellationToken);
    Task<TaskResult> AssignAsync(
        int id, AssignTaskRequest request, CurrentUser actor, CancellationToken cancellationToken);
    Task<TaskResult> ChangeStatusAsync(
        int id, ChangeTaskStatusRequest request, CurrentUser actor, CancellationToken cancellationToken);
}
