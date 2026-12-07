using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using TaskFlow.Application.Abstractions;
using TaskFlow.Infrastructure.Messaging;
using Xunit;

namespace TaskFlow.IntegrationTests;

public sealed class RabbitMqPublisherIntegrationTests
{
    [Fact]
    public void PublishAsync_PublishesPersistentMessageAndWaitsForBrokerConfirmation()
    {
        var uri = Environment.GetEnvironmentVariable("TASKFLOW_RABBITMQ_URI")
            ?? "amqp://guest:guest@localhost:5672/%2f";
        var suffix = Guid.NewGuid().ToString("N");
        var exchange = $"taskflow.test.{suffix}";
        var queue = $"taskflow.test.{suffix}";

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:Exchange"] = exchange,
                ["RabbitMq:Queue"] = queue
            })
            .Build();

        var factory = new ConnectionFactory
        {
            Uri = new Uri(uri),
            AutomaticRecoveryEnabled = true
        };

        using var connection = factory.CreateConnection("TaskFlow.IntegrationTests");
        using var loggerFactory = LoggerFactory.Create(_ => { });
        using var publisher = new RabbitMqIntegrationEventPublisher(
            connection,
            configuration,
            loggerFactory.CreateLogger<RabbitMqIntegrationEventPublisher>());
        using var consumerChannel = connection.CreateModel();

        var message = OutboxMessage.Create(
            "task.completed",
            """{"taskId":"123","completed":true}""",
            DateTimeOffset.UtcNow);

        publisher.PublishAsync(message, CancellationToken.None).GetAwaiter().GetResult();

        var received = consumerChannel.BasicGet(queue, autoAck: false);

        Assert.NotNull(received);
        Assert.Equal(message.Id.ToString(), received.BasicProperties.MessageId);
        Assert.Equal(message.EventType, received.BasicProperties.Type);
        Assert.True(received.BasicProperties.Persistent);
        Assert.Equal(message.Payload, Encoding.UTF8.GetString(received.Body.ToArray()));

        consumerChannel.BasicAck(received.DeliveryTag, multiple: false);
    }
}
