namespace TaskFlow.Api;

public sealed record TaskItem(Guid Id, string Title, bool IsCompleted, DateTimeOffset CreatedAt)
{
    public static TaskItem Create(string title, TimeProvider timeProvider) =>
        new(Guid.NewGuid(), title.Trim(), false, timeProvider.GetUtcNow());

    public TaskItem Complete() => this with { IsCompleted = true };
}

public sealed record CreateTaskRequest(string Title);

public sealed record OperationResult<T>(bool IsSuccess, T? Value, string? Error)
{
    public static OperationResult<T> Success(T value) => new(true, value, null);
    public static OperationResult<T> Failure(string error) => new(false, default, error);
}
