using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using TaskFlow.Application.Abstractions;
using TaskFlow.Infrastructure.Messaging;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TaskFlow")
            ?? "Host=localhost;Port=5432;Database=taskflow;Username=taskflow;Password=taskflow";

        services.AddDbContext<TaskFlowDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(TaskFlowDbContext).Assembly.FullName)));

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IUnitOfWork>(provider =>
            provider.GetRequiredService<TaskFlowDbContext>());

        services.AddSingleton<IConnection>(_ =>
        {
            var uri = configuration["RabbitMq:Uri"]
                ?? "amqp://guest:guest@localhost:5672/%2f";

            var factory = new ConnectionFactory
            {
                Uri = new Uri(uri),
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            return factory.CreateConnection("TaskFlow");
        });

        services.AddScoped<IIntegrationEventPublisher, RabbitMqIntegrationEventPublisher>();

        if (configuration.GetValue<bool>("Outbox:Enabled"))
        {
            services.AddHostedService<OutboxDispatcher>();
        }

        if (configuration.GetValue<bool>("RabbitMq:Consumer:Enabled"))
        {
            services.AddHostedService<RabbitMqIntegrationEventConsumer>();
        }

        return services;
    }
}