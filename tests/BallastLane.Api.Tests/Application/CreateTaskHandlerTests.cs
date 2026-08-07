using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Tasks.Create;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Application;

public class CreateTaskHandlerTests
{
    private static readonly DateTimeOffset UtcNow = new(2026, 8, 7, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(SqliteTestDbContextFactory Factory, Guid UserId)> CreateFactoryWithUserAsync()
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var user = User.Register("owner@example.com", "hash", UtcNow.UtcDateTime);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (factory, user.Id);
    }

    [Fact]
    public async Task Handle_PersistsTask_OwnedByCommandUserId()
    {
        var (factory, userId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new CreateTaskHandler(db, new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new CreateTaskCommand(userId, "Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var stored = await db.Tasks.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(userId, stored.UserId);
    }

    [Fact]
    public async Task Handle_DefaultsOmittedStatus_ToPending()
    {
        var (factory, userId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new CreateTaskHandler(db, new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new CreateTaskCommand(userId, "Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(TaskItemStatus.Pending, result.Value!.Status);
    }

    [Fact]
    public async Task Handle_UsesSuppliedStatus_WhenProvided()
    {
        var (factory, userId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new CreateTaskHandler(db, new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new CreateTaskCommand(userId, "Buy milk", null, "InProgress", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(TaskItemStatus.InProgress, result.Value!.Status);
    }

    [Fact]
    public async Task Handle_NormalizesDueDate_ToUtc()
    {
        var (factory, userId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new CreateTaskHandler(db, new FixedTimeProvider(UtcNow));
        var dueDate = new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.FromHours(-5));

        var result = await handler.Handle(
            new CreateTaskCommand(userId, "Buy milk", null, null, dueDate.ToString("o")),
            TestContext.Current.CancellationToken);

        Assert.Equal(dueDate.UtcDateTime, result.Value!.DueDateUtc);
        Assert.Equal(DateTimeKind.Utc, result.Value.DueDateUtc!.Value.Kind);
    }

    [Fact]
    public async Task Handle_SetsCreatedAndUpdatedTimestamps_FromClock()
    {
        var (factory, userId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new CreateTaskHandler(db, new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new CreateTaskCommand(userId, "Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(UtcNow.UtcDateTime, result.Value!.CreatedAtUtc);
        Assert.Equal(UtcNow.UtcDateTime, result.Value.UpdatedAtUtc);
    }
}
