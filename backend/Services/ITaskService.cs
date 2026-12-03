using backend.Dtos;

namespace backend.Services;

/// <summary>Правила процесса для задач: создание, чтение, назначение, смена статуса.</summary>
public interface ITaskService
{
    Task<IReadOnlyList<TaskResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<TaskResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<TaskResult> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken);
    Task<TaskResult> AssignAsync(int id, AssignTaskRequest request, CancellationToken cancellationToken);
    Task<TaskResult> ChangeStatusAsync(int id, ChangeTaskStatusRequest request, CancellationToken cancellationToken);
}
