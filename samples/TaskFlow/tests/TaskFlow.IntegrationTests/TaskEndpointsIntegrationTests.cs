using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Tasks;
using TaskFlow.Infrastructure.Persistence;
using Xunit;

namespace TaskFlow.IntegrationTests;

public sealed class TaskEndpointsIntegrationTests : IAsyncLifetime
{
    private readonly TaskFlowApiFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await _factory.ResetDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task CreateTask_PersistsItAndReturnsLocation()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { title = "Review PostgreSQL execution plans" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<TaskDto>();
        Assert.NotNull(created);
        Assert.Equal("Review PostgreSQL execution plans", created.Title);

        var getResponse = await _client.GetAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateTask_WhenTitleIsBlank_ReturnsValidationProblem()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { title = " " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CompleteTask_CreatesOutboxMessageInSameDatabase()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { title = "Deliver order" });
        var created = await createResponse.Content.ReadFromJsonAsync<TaskDto>();
        Assert.NotNull(created);

        var completeResponse = await _client.PostAsync(
            $"/api/tasks/{created.Id}/complete",
            content: null);

        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
        var storedTask = await dbContext.Tasks.FindAsync(created.Id);
        var outboxMessage = Assert.Single(dbContext.OutboxMessages);

        Assert.True(storedTask!.IsCompleted);
        Assert.Equal("task.completed", outboxMessage.EventType);
        Assert.Contains(created.Id.ToString(), outboxMessage.Payload);
    }

    [Fact]
    public async Task CompleteTask_WhenRepeated_ReturnsConflict()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { title = "Complete once" });
        var created = await createResponse.Content.ReadFromJsonAsync<TaskDto>();
        Assert.NotNull(created);

        var first = await _client.PostAsync($"/api/tasks/{created.Id}/complete", null);
        var second = await _client.PostAsync($"/api/tasks/{created.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task ListTasks_ReturnsPageMetadata()
    {
        await _client.PostAsJsonAsync("/api/tasks", new { title = "First task" });
        await _client.PostAsJsonAsync("/api/tasks", new { title = "Second task" });

        using var response = await _client.GetAsync("/api/tasks?skip=0&take=1");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, document.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(2, document.RootElement.GetProperty("totalCount").GetInt64());
    }
}
