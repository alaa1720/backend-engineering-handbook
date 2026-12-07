using TaskFlow.Domain;

namespace TaskFlow.Application.Tasks;

public sealed record TaskDto(
    Guid Id,
    string Title,
    bool IsCompleted,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt)
{
    public static TaskDto From(TaskItem task) =>
        new(task.Id, task.Title, task.IsCompleted, task.CreatedAt, task.CompletedAt);
}

public sealed record TaskPageDto(
    IReadOnlyList<TaskDto> Items,
    int Skip,
    int Take,
    long TotalCount);

public sealed record TaskCompletedEvent(
    Guid TaskId,
    string Title,
    DateTimeOffset CompletedAt);
