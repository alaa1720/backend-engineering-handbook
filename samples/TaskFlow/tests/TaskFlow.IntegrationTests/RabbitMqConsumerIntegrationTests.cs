using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using TaskFlow.Infrastructure;
using TaskFlow.Infrastructure.Messaging;
using TaskFlow.Infrastructure.Persistence;
using Xunit;

namespace TaskFlow.IntegrationTests;

public sealed class RabbitMqConsumerIntegrationTests
{
    [Fact]
    public async Task Consumer_DeduplicatesMessagesAndDeadLettersExhaustedRetries()
    {
        var rabbitUri = Environment.GetEnvironmentVariable("TASKFLOW_RABBITMQ_URI")
            ?? "amqp://guest:guest@localhost:5672/%2f";
        var connectionString = Environment.GetEnvironmentVariable("TASKFLOW_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=taskflow_test;Username=taskflow;Password=taskflow";
        var suffix = Guid.NewGuid().ToString("N");
        var exchange = $"taskflow.consumer.test.{suffix}";
        var queue = $"taskflow.consumer.test.{suffix}";
        var dlx = $"taskflow.consumer.dlx.test.{suffix}";
        var dlq = $"taskflow.consumer.dlq.test.{suffix}";

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TaskFlow"] = connectionString,
                ["RabbitMq:Uri"] = rabbitUri,
                ["RabbitMq:Exchange"] = exchange,
                ["RabbitMq:Queue"] = queue,
                ["RabbitMq:DeadLetterExchange"] = dlx,
                ["RabbitMq:DeadLetterQueue"] = dlq
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        using var loggerFactory = LoggerFactory.Create(_ => { });

        var consumer = new RabbitMqIntegrationEventConsumer(
            provider.GetRequiredService<IConnection>(),
            provider.GetRequiredService<IServiceScopeFactory>(),
            configuration,
            loggerFactory.CreateLogger<RabbitMqIntegrationEventConsumer>());

        await consumer.StartAsync(CancellationToken.None);

        try
        {
            await WaitForQueueAsync(rabbitUri, queue);
            using var connection = new ConnectionFactory { Uri = new Uri(rabbitUri) }
                .CreateConnection("TaskFlow.Consumer.IntegrationTests");
            using var channel = connection.CreateModel();
            channel.ConfirmSelect();

            var eventId = Guid.NewGuid();
            Publish(channel, exchange, "task.completed", eventId,
                """{"taskId":"integration-test","completed":true}""");
            Publish(channel, exchange, "task.completed", eventId,
                """{"taskId":"integration-test","completed":true}""");

            await WaitUntilAsync(async () =>
                await CountRowsAsync(provider, "processed_integration_events", eventId) == 1);

            Assert.Equal(1, await CountRowsAsync(provider, "inbox_messages", eventId));
            Assert.Equal(1, await CountRowsAsync(provider, "processed_integration_events", eventId));

            var poisonEventId = Guid.NewGuid();
            Publish(channel, exchange, "unsupported.event", poisonEventId, "{}");
            var deadLetter = await WaitForDeadLetterAsync(rabbitUri, dlq);

            Assert.NotNull(deadLetter);
            Assert.Equal("{}", Encoding.UTF8.GetString(deadLetter!.Body));
            Assert.Equal("max-retries-exceeded",
                ReadHeaderString(deadLetter.Headers, "x-taskflow-dead-letter-reason"));
            Assert.Equal(3, Convert.ToInt32(deadLetter.BasicProperties.Headers!["x-taskflow-retry-count"]));
            Assert.Equal(0, await CountRowsAsync(provider, "inbox_messages", poisonEventId));

            var invalidProperties = channel.CreateBasicProperties();
            invalidProperties.Persistent = true;
            invalidProperties.MessageId = "not-a-guid";
            invalidProperties.Type = "task.completed";
            channel.BasicPublish(exchange, "task.completed", mandatory: true, invalidProperties,
                Encoding.UTF8.GetBytes("{}"));
            Assert.True(channel.WaitForConfirms(TimeSpan.FromSeconds(5)));

            var invalidIdDeadLetter = await WaitForDeadLetterAsync(rabbitUri, dlq);
            Assert.NotNull(invalidIdDeadLetter);
            Assert.Equal("missing-or-invalid-message-id",
                ReadHeaderString(invalidIdDeadLetter!.Headers, "x-taskflow-dead-letter-reason"));
        }
        finally
        {
            await consumer.StopAsync(CancellationToken.None);
            consumer.Dispose();
        }
    }

    private static string ReadHeaderString(IDictionary<string, object> headers, string key)
    {
        var value = headers[key];
        return value switch
        {
            byte[] bytes => Encoding.UTF8.GetString(bytes),
            string text => text,
            _ => value.ToString() ?? string.Empty
        };
    }

    private static void Publish(IModel channel, string exchange, string eventType, Guid id, string payload)
    {
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = id.ToString();
        properties.Type = eventType;
        channel.BasicPublish(exchange, eventType, mandatory: true, properties,
            Encoding.UTF8.GetBytes(payload));
        Assert.True(channel.WaitForConfirms(TimeSpan.FromSeconds(5)));
    }

    private static async Task<int> CountRowsAsync(IServiceProvider provider, string table, Guid id)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
        var connection = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM {table} WHERE message_id = @message_id";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "message_id";
            parameter.Value = id;
            command.Parameters.Add(parameter);
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task WaitForQueueAsync(string uri, string queue)
    {
        await WaitUntilAsync(() =>
        {
            var factory = new ConnectionFactory { Uri = new Uri(uri) };
            using var connection = factory.CreateConnection("TaskFlow.Consumer.Readiness");
            using var channel = connection.CreateModel();
            channel.QueueDeclarePassive(queue);
            return Task.FromResult(true);
        });
    }

    private sealed record DeadLetterMessage(byte[] Body, IDictionary<string, object> Headers);

    private static async Task<DeadLetterMessage?> WaitForDeadLetterAsync(string uri, string queue)
    {
        DeadLetterMessage? result = null;
        await WaitUntilAsync(() =>
        {
            var factory = new ConnectionFactory { Uri = new Uri(uri) };
            using var connection = factory.CreateConnection("TaskFlow.Consumer.DLQ.Test");
            using var channel = connection.CreateModel();
            var delivery = channel.BasicGet(queue, autoAck: true);
            if (delivery is not null)
            {
                result = new DeadLetterMessage(
                    delivery.Body.ToArray(),
                    new Dictionary<string, object>(delivery.BasicProperties.Headers ?? new Dictionary<string, object>()));
            }
            return Task.FromResult(result is not null);
        });
        return result;
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var timeout = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < timeout)
        {
            try
            {
                if (await condition())
                {
                    return;
                }
            }
            catch (Exception) when (DateTime.UtcNow < timeout)
            {
                // The consumer may not have declared its queue yet, or the DLQ may still be empty.
            }

            await Task.Delay(100);
        }

        throw new TimeoutException("The expected RabbitMQ/PostgreSQL state was not reached within 20 seconds.");
    }
}
