using Microsoft.EntityFrameworkCore;
using TaskFlowApp.Data;

namespace TaskFlowApp.Services;

public class TaskService(ApplicationDbContext db) : ITaskService
{
    public async Task<IReadOnlyList<TaskItem>> GetTasksAsync(
        string userId,
        string? search,
        TaskPriority? priority,
        CancellationToken cancellationToken = default)
    {
        var query = db.TaskItems.AsNoTracking().Where(t => t.OwnerUserId == userId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.Title.Contains(term) ||
                (t.Description != null && t.Description.Contains(term)));
        }

        if (priority is { } p)
        {
            query = query.Where(t => t.Priority == p);
        }

        return await query
            .OrderByDescending(t => t.UpdatedUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<TaskItem?> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default) =>
        db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.OwnerUserId == userId, cancellationToken);

    public async Task<TaskItem> CreateAsync(
        string userId,
        string title,
        string? description,
        WorkItemStatus status,
        TaskPriority priority,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Status = status,
            Priority = priority,
            OwnerUserId = userId,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        db.TaskItems.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<TaskItem?> UpdateAsync(
        string userId,
        Guid id,
        string title,
        string? description,
        WorkItemStatus status,
        TaskPriority priority,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == id && t.OwnerUserId == userId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Title = title.Trim();
        entity.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        entity.Status = status;
        entity.Priority = priority;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<bool> DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == id && t.OwnerUserId == userId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        db.TaskItems.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
