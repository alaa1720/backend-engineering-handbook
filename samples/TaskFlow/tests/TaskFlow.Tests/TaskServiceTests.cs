using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Tasks;
using TaskFlow.Domain;
using Xunit;

namespace TaskFlow.Tests;

public sealed class TaskServiceTests
{
    [Fact]
    public async Task Create_WhenTitleIsBlank_ReturnsValidationFailure()
    {
        var service = CreateService();

        var result = await service.CreateAsync("  ", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("validation", result.ErrorCode);
        Assert.Equal("Title is required.", result.Error);
    }

    [Fact]
    public async Task Create_WhenTitleIsValid_TrimsAndStoresTask()
    {
        var repository = new FakeTaskRepository();
        var service = CreateService(repository: repository);

        var result = await service.CreateAsync("  Write tests  ", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Write tests", result.Value!.Title);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task Create_WhenTitleIsTooLong_ReturnsValidationFailure()
    {
        var service = CreateService();

        var result = await service.CreateAsync(new string('x', 121), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("validation", result.ErrorCode);
    }

    [Fact]
    public async Task Complete_WhenTaskExists_CompletesTaskAndCreatesOutboxMessage()
    {
        var repository = new FakeTaskRepository();
        var outbox = new FakeOutboxRepository();
        var service = CreateService(repository, outbox);
        var created = await service.CreateAsync("Finish handbook", CancellationToken.None);

        var result = await service.CompleteAsync(created.Value!.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsCompleted);
        Assert.NotNull(result.Value.CompletedAt);
        Assert.Single(outbox.Messages);
        Assert.Equal("task.completed", outbox.Messages[0].EventType);
        Assert.Contains(created.Value.Id.ToString(), outbox.Messages[0].Payload);
    }

    [Fact]
    public async Task Complete_WhenTaskDoesNotExist_ReturnsNotFound()
    {
        var service = CreateService();

        var result = await service.CompleteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.ErrorCode);
    }

    [Fact]
    public async Task Complete_WhenAlreadyCompleted_ReturnsConflict()
    {
        var service = CreateService();
        var created = await service.CreateAsync("Finish handbook", CancellationToken.None);
        await service.CompleteAsync(created.Value!.Id, CancellationToken.None);

        var result = await service.CompleteAsync(created.Value.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("conflict", result.ErrorCode);
    }

    [Fact]
    public async Task List_NormalizesPagingAndReturnsTotalCount()
    {
        var repository = new FakeTaskRepository();
        var service = CreateService(repository: repository);
        await service.CreateAsync("First", CancellationToken.None);
        await service.CreateAsync("Second", CancellationToken.None);

        var result = await service.ListAsync(skip: -5, take: 500, CancellationToken.None);

        Assert.Equal(0, result.Skip);
        Assert.Equal(100, result.Take);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    private static TaskService CreateService(
        FakeTaskRepository? repository = null,
        FakeOutboxRepository? outbox = null) =>
        new(
            repository ?? new FakeTaskRepository(),
            outbox ?? new FakeOutboxRepository(),
            new FakeUnitOfWork(),
            TimeProvider.System);

    private sealed class FakeTaskRepository : ITaskRepository
    {
        private readonly Dictionary<Guid, TaskItem> _items = [];

        public IReadOnlyCollection<TaskItem> Items => _items.Values;

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<TaskItem>> ListAsync(
            int skip,
            int take,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<TaskItem> result = _items.Values
                .OrderByDescending(x => x.CreatedAt)
                .Skip(skip)
                .Take(take)
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<long> CountAsync(CancellationToken cancellationToken) =>
            Task.FromResult((long)_items.Count);

        public void Add(TaskItem task) => _items.Add(task.Id, task);
    }

    private sealed class FakeOutboxRepository : IOutboxRepository
    {
        public List<OutboxMessage> Messages { get; } = [];

        public void Add(OutboxMessage message) => Messages.Add(message);

        public Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
            int take,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>(
                Messages.Where(x => x.ProcessedAt is null).Take(take).ToArray());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(1);
    }
}
