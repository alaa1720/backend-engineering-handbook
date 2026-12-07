using System.Collections.Concurrent;

namespace TaskFlow.Api;

public interface ITaskRepository
{
    IReadOnlyCollection<TaskItem> GetAll();
    TaskItem? Get(Guid id);
    void Add(TaskItem task);
    void Update(TaskItem task);
}

public sealed class TaskService(ITaskRepository repository, TimeProvider timeProvider)
{
    public IReadOnlyCollection<TaskItem> GetAll() => repository.GetAll();

    public TaskItem? Get(Guid id) => repository.Get(id);

    public OperationResult<TaskItem> Create(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return OperationResult<TaskItem>.Failure("Title is required.");

        if (title.Trim().Length > 120)
            return OperationResult<TaskItem>.Failure("Title must be 120 characters or fewer.");

        var task = TaskItem.Create(title, timeProvider);
        repository.Add(task);
        return OperationResult<TaskItem>.Success(task);
    }

    public OperationResult<TaskItem> Complete(Guid id)
    {
        var task = repository.Get(id);
        if (task is null)
            return OperationResult<TaskItem>.Failure("Task was not found.");

        if (task.IsCompleted)
            return OperationResult<TaskItem>.Failure("Task is already completed.");

        var completed = task.Complete();
        repository.Update(completed);
        return OperationResult<TaskItem>.Success(completed);
    }
}

public sealed class InMemoryTaskRepository : ITaskRepository
{
    private readonly ConcurrentDictionary<Guid, TaskItem> _tasks = new();

    public IReadOnlyCollection<TaskItem> GetAll() =>
        _tasks.Values.OrderByDescending(x => x.CreatedAt).ToArray();

    public TaskItem? Get(Guid id) =>
        _tasks.GetValueOrDefault(id);

    public void Add(TaskItem task)
    {
        if (!_tasks.TryAdd(task.Id, task))
            throw new InvalidOperationException("A task with the same identifier already exists.");
    }

    public void Update(TaskItem task) => _tasks[task.Id] = task;
}
