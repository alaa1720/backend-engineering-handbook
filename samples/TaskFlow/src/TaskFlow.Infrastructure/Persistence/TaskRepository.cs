using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Abstractions;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class TaskRepository(TaskFlowDbContext dbContext) : ITaskRepository
{
    public Task<TaskItem?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        dbContext.Tasks.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TaskItem>> ListAsync(
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        await dbContext.Tasks
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<long> CountAsync(CancellationToken cancellationToken) =>
        dbContext.Tasks.LongCountAsync(cancellationToken);

    public void Add(TaskItem task) => dbContext.Tasks.Add(task);
}
