using Microsoft.Extensions.Logging;
using TaskFlow.Application.Abstractions;

namespace TaskFlow.Infrastructure.Messaging;

public sealed class LoggingIntegrationEventPublisher(
    ILogger<LoggingIntegrationEventPublisher> logger) : IIntegrationEventPublisher
{
    public Task PublishAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Dispatching integration event {EventType} with message {MessageId}: {Payload}",
            message.EventType,
            message.Id,
            message.Payload);

        return Task.CompletedTask;
    }
}
