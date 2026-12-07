using TaskFlow.Application.Tasks;

namespace TaskFlow.Api.Endpoints;

public sealed record CreateTaskRequest(string? Title);

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tasks").WithTags("Tasks");

        group.MapGet("/", async (
            int? skip,
            int? take,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var page = await service.ListAsync(skip ?? 0, take ?? 20, cancellationToken);
            return Results.Ok(page);
        }).WithName("ListTasks");

        group.MapGet("/{id:guid}", async (
            Guid id,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetAsync(id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.Error });
        }).WithName("GetTask");

        group.MapPost("/", async (
            CreateTaskRequest request,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateAsync(request.Title, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/tasks/{result.Value!.Id}", result.Value)
                : Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["title"] = [result.Error!]
                });
        }).WithName("CreateTask");

        group.MapPost("/{id:guid}/complete", async (
            Guid id,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CompleteAsync(id, cancellationToken);
            if (result.IsSuccess) return Results.Ok(result.Value);

            return result.ErrorCode switch
            {
                "not_found" => Results.NotFound(new { error = result.Error }),
                "conflict" => Results.Conflict(new { error = result.Error }),
                _ => Results.Problem(title: result.Error)
            };
        }).WithName("CompleteTask");

        return endpoints;
    }
}
