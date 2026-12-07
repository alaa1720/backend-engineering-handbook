namespace TaskFlow.Application.Abstractions;

public interface IOutboxRepository
{
    void Add(OutboxMessage message);

    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
        int take,
        CancellationToken cancellationToken);
}
