using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Tasks.Update;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;

namespace BallastLane.Api.Tests.Application;

public class UpdateTaskHandlerTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTimeOffset UpdatedAt = new(2026, 8, 8, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(SqliteTestDbContextFactory Factory, Guid UserId, TaskItem Task)> SeedTaskAsync(
        TaskItemStatus status = TaskItemStatus.Pending)
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var user = User.Register("owner@example.com", "hash", UtcNow);
        db.Users.Add(user);
        var task = TaskItem.Create(user.Id, "Buy milk", "2%", status, null, UtcNow);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (factory, user.Id, task);
    }

    [Fact]
    public async Task Handle_UpdatesTask_WhenOwnedByRequestingUser()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));

        var result = await handler.Handle(
            new UpdateTaskCommand(userId, task.Id, null, "Buy bread", "Wholegrain", "InProgress", null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Buy bread", result.Value!.Title);
        Assert.Equal("Wholegrain", result.Value.Description);
        Assert.Equal(TaskItemStatus.InProgress, result.Value.Status);
    }

    [Fact]
    public async Task Handle_ChangesUpdatedAtUtc_ButNotCreatedAtUtc_OrOwner()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));

        var result = await handler.Handle(
            new UpdateTaskCommand(userId, task.Id, null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(task.CreatedAtUtc, result.Value!.CreatedAtUtc);
        Assert.Equal(UpdatedAt.UtcDateTime, result.Value.UpdatedAtUtc);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForUnknownTaskId()
    {
        var (factory, userId, _) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));

        var result = await handler.Handle(
            new UpdateTaskCommand(userId, Guid.NewGuid(), null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForAnotherUsersTask()
    {
        var (factory, _, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));
        var anotherUserId = Guid.NewGuid();

        var result = await handler.Handle(
            new UpdateTaskCommand(anotherUserId, task.Id, null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_DoesNotModify_WhenTaskNotOwnedByRequestingUser()
    {
        var (factory, _, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));
        var anotherUserId = Guid.NewGuid();

        await handler.Handle(
            new UpdateTaskCommand(anotherUserId, task.Id, null, "Hijacked title", null, "Pending", null),
            TestContext.Current.CancellationToken);

        await using var verifyDb = factory.CreateContext();
        var stored = await verifyDb.Tasks.FindAsync([task.Id], TestContext.Current.CancellationToken);
        Assert.Equal("Buy milk", stored!.Title);
    }

    [Fact]
    public async Task Handle_Throws_ForDisallowedStatusTransition()
    {
        var (factory, userId, task) = await SeedTaskAsync(TaskItemStatus.InProgress);
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new UpdateTaskHandler(db, new FixedTimeProvider(UpdatedAt));

        await Assert.ThrowsAsync<TaskStatusTransitionException>(() => handler.Handle(
            new UpdateTaskCommand(userId, task.Id, null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken).AsTask());
    }
}
