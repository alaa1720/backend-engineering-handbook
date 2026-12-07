using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Abstractions;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class OutboxRepository(TaskFlowDbContext dbContext) : IOutboxRepository
{
    public void Add(OutboxMessage message) =>
        dbContext.OutboxMessages.Add(message);

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
        int take,
        CancellationToken cancellationToken) =>
        await dbContext.OutboxMessages
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
}
