using TaskFlow.Application.Tasks;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;
using Xunit;

namespace TaskFlow.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_DoesNotReferenceApplicationInfrastructureOrFrameworks()
    {
        var references = typeof(TaskItem).Assembly
            .GetReferencedAssemblies()
            .Select(x => x.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain("TaskFlow.Application", references);
        Assert.DoesNotContain("TaskFlow.Infrastructure", references);
        Assert.DoesNotContain(references, name =>
            name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
            name.StartsWith("Npgsql", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrPersistenceFrameworks()
    {
        var references = typeof(TaskService).Assembly
            .GetReferencedAssemblies()
            .Select(x => x.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("TaskFlow.Domain", references);
        Assert.DoesNotContain("TaskFlow.Infrastructure", references);
        Assert.DoesNotContain(references, name =>
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
            name.StartsWith("Npgsql", StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_ImplementsApplicationBoundary()
    {
        var references = typeof(DependencyInjection).Assembly
            .GetReferencedAssemblies()
            .Select(x => x.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("TaskFlow.Application", references);
        Assert.Contains("TaskFlow.Domain", references);
    }
}
