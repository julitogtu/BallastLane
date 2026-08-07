using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Tasks.Delete;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Application;

public class DeleteTaskHandlerTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<(SqliteTestDbContextFactory Factory, Guid UserId, TaskItem Task)> SeedTaskAsync()
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var user = User.Register("owner@example.com", "hash", UtcNow);
        db.Users.Add(user);
        var task = TaskItem.Create(user.Id, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (factory, user.Id, task);
    }

    [Fact]
    public async Task Handle_DeletesTask_WhenOwnedByRequestingUser()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new DeleteTaskHandler(db);

        var result = await handler.Handle(
            new DeleteTaskCommand(userId, task.Id),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        await using var verifyDb = factory.CreateContext();
        var stored = await verifyDb.Tasks.AsNoTracking().FirstOrDefaultAsync(
            t => t.Id == task.Id, TestContext.Current.CancellationToken);
        Assert.Null(stored);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForUnknownTaskId()
    {
        var (factory, userId, _) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new DeleteTaskHandler(db);

        var result = await handler.Handle(
            new DeleteTaskCommand(userId, Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForAnotherUsersTask()
    {
        var (factory, _, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new DeleteTaskHandler(db);
        var anotherUserId = Guid.NewGuid();

        var result = await handler.Handle(
            new DeleteTaskCommand(anotherUserId, task.Id),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_DoesNotDeleteTask_WhenAttemptedByAnotherUser()
    {
        var (factory, _, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new DeleteTaskHandler(db);
        var anotherUserId = Guid.NewGuid();

        await handler.Handle(
            new DeleteTaskCommand(anotherUserId, task.Id),
            TestContext.Current.CancellationToken);

        await using var verifyDb = factory.CreateContext();
        var stored = await verifyDb.Tasks.AsNoTracking().FirstOrDefaultAsync(
            t => t.Id == task.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(stored);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForRepeatedDelete()
    {
        var (factory, userId, task) = await SeedTaskAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();
        var handler = new DeleteTaskHandler(db);
        await handler.Handle(new DeleteTaskCommand(userId, task.Id), TestContext.Current.CancellationToken);

        await using var secondDb = factory.CreateContext();
        var secondHandler = new DeleteTaskHandler(secondDb);
        var result = await secondHandler.Handle(
            new DeleteTaskCommand(userId, task.Id),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }
}
