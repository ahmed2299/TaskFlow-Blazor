using TaskFlowApp.Data;

namespace TaskFlowApp.Services;

public interface ITaskService
{
    Task<IReadOnlyList<TaskItem>> GetTasksAsync(
        string userId,
        string? search,
        TaskPriority? priority,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default);

    Task<TaskItem> CreateAsync(
        string userId,
        string title,
        string? description,
        WorkItemStatus status,
        TaskPriority priority,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> UpdateAsync(
        string userId,
        Guid id,
        string title,
        string? description,
        WorkItemStatus status,
        TaskPriority priority,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
}
