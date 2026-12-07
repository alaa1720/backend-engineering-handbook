namespace TaskFlow.Domain;

public sealed class TaskItem
{
    private TaskItem()
    {
    }

    private TaskItem(Guid id, string title, DateTimeOffset createdAt)
    {
        Id = id;
        Title = title;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public bool IsCompleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public static TaskItem Create(string title, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var normalizedTitle = title.Trim();
        if (normalizedTitle.Length > 120)
        {
            throw new ArgumentOutOfRangeException(
                nameof(title),
                "Task titles cannot exceed 120 characters.");
        }

        return new TaskItem(Guid.NewGuid(), normalizedTitle, createdAt);
    }

    public bool TryComplete(DateTimeOffset completedAt)
    {
        if (IsCompleted)
        {
            return false;
        }

        IsCompleted = true;
        CompletedAt = completedAt;
        return true;
    }
}
