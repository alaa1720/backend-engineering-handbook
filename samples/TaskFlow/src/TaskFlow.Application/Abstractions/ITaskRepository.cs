using TaskFlow.Domain;

namespace TaskFlow.Application.Abstractions;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TaskItem>> ListAsync(
        int skip,
        int take,
        CancellationToken cancellationToken);

    Task<long> CountAsync(CancellationToken cancellationToken);

    void Add(TaskItem task);
}
