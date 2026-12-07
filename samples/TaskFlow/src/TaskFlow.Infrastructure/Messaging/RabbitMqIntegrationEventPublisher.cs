using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using TaskFlow.Application.Abstractions;

namespace TaskFlow.Infrastructure.Messaging;

public sealed class RabbitMqIntegrationEventPublisher : IIntegrationEventPublisher, IDisposable
{
    private readonly IModel _channel;
    private readonly string _exchange;
    private readonly ILogger<RabbitMqIntegrationEventPublisher> _logger;

    public RabbitMqIntegrationEventPublisher(
        IConnection connection,
        IConfiguration configuration,
        ILogger<RabbitMqIntegrationEventPublisher> logger)
    {
        _logger = logger;
        _exchange = configuration["RabbitMq:Exchange"] ?? "taskflow.events";
        var queue = configuration["RabbitMq:Queue"] ?? "taskflow.events";

        _channel = connection.CreateModel();
        _channel.ExchangeDeclare(
            exchange: _exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        _channel.QueueDeclare(
            queue: queue,
            durable: true,
            exclusive: false,
            autoDelete: false);

        _channel.QueueBind(
            queue: queue,
            exchange: _exchange,
            routingKey: "#");

        // The outbox is marked processed only after RabbitMQ confirms the publish.
        _channel.ConfirmSelect();
    }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = message.Id.ToString();
        properties.Type = message.EventType;
        properties.Timestamp = new AmqpTimestamp(message.OccurredAt.ToUnixTimeSeconds());

        var body = Encoding.UTF8.GetBytes(message.Payload);

        _channel.BasicPublish(
            exchange: _exchange,
            routingKey: message.EventType,
            mandatory: true,
            basicProperties: properties,
            body: body);

        if (!_channel.WaitForConfirms(TimeSpan.FromSeconds(5)))
        {
            throw new InvalidOperationException(
                $"RabbitMQ did not confirm integration event {message.Id}.");
        }

        _logger.LogInformation(
            "Published integration event {EventType} with message {MessageId} to {Exchange}.",
            message.EventType,
            message.Id,
            _exchange);

        return Task.CompletedTask;
    }

    public void Dispose() => _channel.Dispose();
}
