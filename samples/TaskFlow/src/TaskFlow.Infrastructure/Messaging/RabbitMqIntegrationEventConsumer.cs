using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Infrastructure.Messaging;

public sealed class RabbitMqIntegrationEventConsumer(
    IConnection connection,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<RabbitMqIntegrationEventConsumer> logger) : BackgroundService
{
    private const int MaxRetries = 3;
    private readonly string _exchange = configuration["RabbitMq:Exchange"] ?? "taskflow.events";
    private readonly string _queue = configuration["RabbitMq:Queue"] ?? "taskflow.events";
    private readonly string _deadLetterExchange = configuration["RabbitMq:DeadLetterExchange"] ?? "taskflow.events.dlx";
    private readonly string _deadLetterQueue = configuration["RabbitMq:DeadLetterQueue"] ?? "taskflow.events.dlq";
    private IModel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await EnsureInboxTableAsync(stoppingToken);

        _channel = connection.CreateModel();
        _channel.BasicQos(0, prefetchCount: 1, global: false);
        _channel.ConfirmSelect();
        _channel.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(_queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_queue, _exchange, "#");
        _channel.ExchangeDeclare(_deadLetterExchange, ExchangeType.Direct, durable: true);
        _channel.QueueDeclare(_deadLetterQueue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_deadLetterQueue, _deadLetterExchange, "dead");

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, args) =>
        {
            _ = ProcessDeliveryAsync(args, stoppingToken);
        };

        _channel.BasicConsume(_queue, autoAck: false, consumer);
        logger.LogInformation("RabbitMQ consumer started on queue {Queue}.", _queue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal hosted-service shutdown.
        }
    }

    private async Task ProcessDeliveryAsync(BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        var body = delivery.Body.ToArray();
        try
        {
            var messageId = delivery.BasicProperties.MessageId;
            if (!Guid.TryParse(messageId, out var eventId))
            {
                await SendToDeadLetterAsync(delivery, "missing-or-invalid-message-id", body);
                _channel!.BasicAck(delivery.DeliveryTag, multiple: false);
                return;
            }

            var eventType = delivery.BasicProperties.Type ?? delivery.RoutingKey;
            var payload = Encoding.UTF8.GetString(body);

            var alreadyProcessed = await RecordAndHandleAsync(
                eventId, eventType, payload, cancellationToken);

            _channel!.BasicAck(delivery.DeliveryTag, multiple: false);
            if (alreadyProcessed)
            {
                logger.LogInformation("Acknowledged duplicate integration event {MessageId}.", messageId);
            }
            else
            {
                logger.LogInformation("Processed integration event {EventType} ({MessageId}).", eventType, messageId);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Leave unacknowledged; RabbitMQ will redeliver after the channel closes.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to process RabbitMQ delivery {DeliveryTag}.", delivery.DeliveryTag);
            try
            {
                var retryCount = GetRetryCount(delivery.BasicProperties);
                if (retryCount >= MaxRetries)
                {
                    await SendToDeadLetterAsync(delivery, "max-retries-exceeded", body);
                    _channel!.BasicAck(delivery.DeliveryTag, multiple: false);
                }
                else
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, retryCount));
                    logger.LogWarning("Waiting {RetryDelay} before retrying message {MessageId}.", delay, delivery.BasicProperties.MessageId);
                    await Task.Delay(delay, cancellationToken);
                    PublishRetry(delivery, retryCount + 1, body);
                    _channel!.BasicAck(delivery.DeliveryTag, multiple: false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Leave the delivery unacknowledged so RabbitMQ can redeliver it after shutdown.
            }
            catch (Exception retryException)
            {
                logger.LogError(retryException, "Could not route failed message; returning it to the source queue.");
                _channel!.BasicNack(delivery.DeliveryTag, multiple: false, requeue: true);
            }
        }
    }

    private async Task<bool> RecordAndHandleAsync(
        Guid eventId,
        string eventType,
        string payload,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO inbox_messages (message_id, event_type, processed_at)
            VALUES ({eventId}, {eventType}, {DateTimeOffset.UtcNow})
            ON CONFLICT (message_id) DO NOTHING;", cancellationToken);

        if (inserted == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        // This is the consumer's application boundary. Replace/extend this switch with
        // real handlers as new integration event contracts are introduced.
        switch (eventType)
        {
            case "task.completed":
                await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO processed_integration_events (message_id, event_type, payload, processed_at) VALUES ({eventId}, {eventType}, {payload}, {DateTimeOffset.UtcNow});", cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"No handler is registered for integration event '{eventType}'.");
        }

        await transaction.CommitAsync(cancellationToken);
        return false;
    }

    private void PublishRetry(BasicDeliverEventArgs delivery, int retryCount, byte[] body)
    {
        var properties = _channel!.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = delivery.BasicProperties.ContentType;
        properties.MessageId = delivery.BasicProperties.MessageId;
        properties.Type = delivery.BasicProperties.Type;
        properties.Headers = delivery.BasicProperties.Headers is null
            ? new Dictionary<string, object>()
            : new Dictionary<string, object>(delivery.BasicProperties.Headers);
        properties.Headers["x-taskflow-retry-count"] = retryCount;

        _channel.BasicPublish(
            _exchange,
            delivery.RoutingKey,
            mandatory: true,
            basicProperties: properties,
            body: body);
        if (!_channel.WaitForConfirms(TimeSpan.FromSeconds(5)))
        {
            throw new InvalidOperationException("RabbitMQ did not confirm retry publish.");
        }
        logger.LogWarning("Requeued message {MessageId} for retry {RetryCount}/{MaxRetries}.",
            properties.MessageId, retryCount, MaxRetries);
    }

    private async Task SendToDeadLetterAsync(BasicDeliverEventArgs delivery, string reason, byte[] body)
    {
        var properties = _channel!.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = delivery.BasicProperties.ContentType;
        properties.MessageId = delivery.BasicProperties.MessageId;
        properties.Type = delivery.BasicProperties.Type;
        properties.Headers = delivery.BasicProperties.Headers is null
            ? new Dictionary<string, object>()
            : new Dictionary<string, object>(delivery.BasicProperties.Headers);
        properties.Headers["x-taskflow-dead-letter-reason"] = reason;

        _channel.BasicPublish(
            _deadLetterExchange, "dead", mandatory: true,
            basicProperties: properties, body: delivery.Body);
        if (!_channel.WaitForConfirms(TimeSpan.FromSeconds(5)))
        {
            throw new InvalidOperationException("RabbitMQ did not confirm dead-letter publish.");
        }

        await Task.CompletedTask;
        logger.LogError("Moved message {MessageId} to {DeadLetterQueue}: {Reason}.",
            properties.MessageId, _deadLetterQueue, reason);
    }

    private static int GetRetryCount(IBasicProperties properties)
    {
        if (properties.Headers is null ||
            !properties.Headers.TryGetValue("x-taskflow-retry-count", out var value))
        {
            return 0;
        }

        return value switch
        {
            byte number => number,
            int number => number,
            long number => checked((int)number),
            _ => 0
        };
    }

    private async Task EnsureInboxTableAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS inbox_messages (
                message_id uuid PRIMARY KEY,
                event_type varchar(200) NOT NULL,
                processed_at timestamp with time zone NOT NULL
            );
            CREATE TABLE IF NOT EXISTS processed_integration_events (
                message_id uuid PRIMARY KEY,
                event_type varchar(200) NOT NULL,
                payload text NOT NULL,
                processed_at timestamp with time zone NOT NULL
            );
            """, cancellationToken);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}