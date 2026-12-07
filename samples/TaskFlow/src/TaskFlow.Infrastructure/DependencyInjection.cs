using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        services.AddScoped<IIntegrationEventPublisher, LoggingIntegrationEventPublisher>();

        if (configuration.GetValue<bool>("Outbox:Enabled"))
        {
            services.AddHostedService<OutboxDispatcher>();
        }

        return services;
    }
}
