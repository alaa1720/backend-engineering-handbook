using TaskFlow.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITaskRepository, InMemoryTaskRepository>();
builder.Services.AddSingleton<TaskService>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/api/tasks", (TaskService service) =>
    Results.Ok(service.GetAll()));

app.MapPost("/api/tasks", (CreateTaskRequest request, TaskService service) =>
{
    var result = service.Create(request.Title);
    return result.IsSuccess
        ? Results.Created($"/api/tasks/{result.Value!.Id}", result.Value)
        : Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["title"] = [result.Error!]
        });
});

app.MapGet("/api/tasks/{id:guid}", (Guid id, TaskService service) =>
{
    var task = service.Get(id);
    return task is null ? Results.NotFound() : Results.Ok(task);
});

app.MapPost("/api/tasks/{id:guid}/complete", (Guid id, TaskService service) =>
{
    var result = service.Complete(id);
    if (result.IsSuccess) return Results.Ok(result.Value);
    return result.Error == "Task was not found."
        ? Results.NotFound(new { error = result.Error })
        : Results.Conflict(new { error = result.Error });
});

app.Run();

public partial class Program { }
