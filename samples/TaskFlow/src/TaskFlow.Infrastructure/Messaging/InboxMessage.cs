namespace TaskFlow.Infrastructure.Messaging;

/// <summary>
/// Relational shape used by RabbitMqIntegrationEventConsumer's inbox insert.
/// The primary key on message_id provides the idempotency guarantee.
/// </summary>
internal sealed class InboxMessage
{
    public Guid MessageId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; }
}