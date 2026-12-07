using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.IntegrationTests;

public sealed class TaskFlowApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        Environment.GetEnvironmentVariable("TASKFLOW_TEST_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=taskflow_test;Username=taskflow;Password=taskflow";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TaskFlow"] = _connectionString,
                ["Database:ApplyMigrations"] = "false",
                ["Outbox:Enabled"] = "false"
            });
        });
    }

    public async Task ResetDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();

        await dbContext.Database.MigrateAsync();
        await dbContext.OutboxMessages.ExecuteDeleteAsync();
        await dbContext.Tasks.ExecuteDeleteAsync();
    }
}
