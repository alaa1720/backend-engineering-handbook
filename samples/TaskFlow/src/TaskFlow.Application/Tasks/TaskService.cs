using System.Text.Json;
using TaskFlow.Application.Abstractions;
using TaskFlow.Domain;

namespace TaskFlow.Application.Tasks;

public sealed class TaskService(
    ITaskRepository tasks,
    IOutboxRepository outbox,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;

    public async Task<TaskPageDto> ListAsync(
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var normalizedSkip = Math.Max(0, skip);
        var normalizedTake = Math.Clamp(
            take <= 0 ? DefaultPageSize : take,
            1,
            MaximumPageSize);

        var entities = await tasks.ListAsync(
            normalizedSkip,
            normalizedTake,
            cancellationToken);

        var totalCount = await tasks.CountAsync(cancellationToken);

        return new TaskPageDto(
            entities.Select(TaskDto.From).ToArray(),
            normalizedSkip,
            normalizedTake,
            totalCount);
    }

    public async Task<OperationResult<TaskDto>> GetAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var task = await tasks.GetByIdAsync(id, cancellationToken);
        return task is null
            ? OperationResult<TaskDto>.Failure("not_found", "Task was not found.")
            : OperationResult<TaskDto>.Success(TaskDto.From(task));
    }

    public async Task<OperationResult<TaskDto>> CreateAsync(
        string? title,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return OperationResult<TaskDto>.Failure(
                "validation",
                "Title is required.");
        }

        var normalizedTitle = title.Trim();
        if (normalizedTitle.Length > 120)
        {
            return OperationResult<TaskDto>.Failure(
                "validation",
                "Title must be 120 characters or fewer.");
        }

        var task = TaskItem.Create(normalizedTitle, timeProvider.GetUtcNow());
        tasks.Add(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult<TaskDto>.Success(TaskDto.From(task));
    }

    public async Task<OperationResult<TaskDto>> CompleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var task = await tasks.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            return OperationResult<TaskDto>.Failure(
                "not_found",
                "Task was not found.");
        }

        var completedAt = timeProvider.GetUtcNow();
        if (!task.TryComplete(completedAt))
        {
            return OperationResult<TaskDto>.Failure(
                "conflict",
                "Task is already completed.");
        }

        var integrationEvent = new TaskCompletedEvent(
            task.Id,
            task.Title,
            completedAt);

        outbox.Add(OutboxMessage.Create(
            "task.completed",
            JsonSerializer.Serialize(integrationEvent),
            completedAt));

        // EF Core wraps these tracked changes in one database transaction.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult<TaskDto>.Success(TaskDto.From(task));
    }
}
