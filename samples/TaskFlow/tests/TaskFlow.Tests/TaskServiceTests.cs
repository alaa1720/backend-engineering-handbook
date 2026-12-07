using TaskFlow.Api;
using Xunit;

namespace TaskFlow.Tests;

public sealed class TaskServiceTests
{
    private static TaskService CreateService() =>
        new(new InMemoryTaskRepository(), TimeProvider.System);

    [Fact]
    public void Create_WhenTitleIsBlank_ReturnsValidationFailure()
    {
        var result = CreateService().Create("   ");

        Assert.False(result.IsSuccess);
        Assert.Equal("Title is required.", result.Error);
    }

    [Fact]
    public void Create_WhenTitleIsValid_TrimsAndStoresTask()
    {
        var service = CreateService();

        var result = service.Create("  Write tests  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Write tests", result.Value!.Title);
        Assert.Single(service.GetAll());
    }

    [Fact]
    public void Complete_WhenTaskExists_MarksItCompleted()
    {
        var service = CreateService();
        var created = service.Create("Finish handbook").Value!;

        var result = service.Complete(created.Id);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsCompleted);
    }

    [Fact]
    public void Complete_WhenTaskDoesNotExist_ReturnsFailure()
    {
        var result = CreateService().Complete(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal("Task was not found.", result.Error);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ReturnsConflictFailure()
    {
        var service = CreateService();
        var created = service.Create("Finish handbook").Value!;
        _ = service.Complete(created.Id);

        var result = service.Complete(created.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal("Task is already completed.", result.Error);
    }
}
