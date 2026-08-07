using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Tasks.GetById;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;

namespace BallastLane.Api.Tests.Application;

public class GetTaskByIdHandlerTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<(SqliteTestDbContextFactory Factory, Guid UserId, TaskItem Task)> SeedTaskAsync()
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var user = User.Register("owner@example.com", "hash", UtcNow);
        db.Users.Add(user);
        var task = TaskItem.Create(user.Id, "Buy milk", "2%", TaskItemStatus.Pending, null, UtcNow);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (factory, user.Id, task);
    }

    [Fact]
    public async Task Handle_ReturnsTask_WhenOwnedByRequestingUser()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new GetTaskByIdHandler(db);

        var result = await handler.Handle(
            new GetTaskByIdQuery(userId, task.Id),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(task.Id, result.Value!.Id);
        Assert.Equal("Buy milk", result.Value.Title);
        Assert.Equal("2%", result.Value.Description);
        Assert.Equal(TaskItemStatus.Pending, result.Value.Status);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForUnknownTaskId()
    {
        var (factory, userId, _) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new GetTaskByIdHandler(db);

        var result = await handler.Handle(
            new GetTaskByIdQuery(userId, Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForAnotherUsersTask()
    {
        var (factory, _, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new GetTaskByIdHandler(db);
        var anotherUserId = Guid.NewGuid();

        var result = await handler.Handle(
            new GetTaskByIdQuery(anotherUserId, task.Id),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_DoesNotAttachOrTrackAnyEntity()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new GetTaskByIdHandler(db);

        await handler.Handle(new GetTaskByIdQuery(userId, task.Id), TestContext.Current.CancellationToken);

        Assert.Empty(db.ChangeTracker.Entries());
    }
}
