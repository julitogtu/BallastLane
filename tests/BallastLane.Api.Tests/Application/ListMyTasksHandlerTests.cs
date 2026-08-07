using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Tasks.List;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;

namespace BallastLane.Api.Tests.Application;

public class ListMyTasksHandlerTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<(SqliteTestDbContextFactory Factory, Guid UserId)> CreateFactoryWithUserAsync(
        string email = "owner@example.com")
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var user = User.Register(email, "hash", UtcNow);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (factory, user.Id);
    }

    [Fact]
    public async Task Handle_ReturnsOnlyTasksOwnedByRequestingUser()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();
        var other = User.Register("other@example.com", "hash", UtcNow);
        seedDb.Users.Add(other);
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Owner task", null, TaskItemStatus.Pending, null, UtcNow));
        seedDb.Tasks.Add(TaskItem.Create(other.Id, "Other task", null, TaskItemStatus.Pending, null, UtcNow));
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        var result = await handler.Handle(
            new ListMyTasksQuery(ownerId, null, null, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal("Owner task", result.Value.Items[0].Title);
    }

    [Fact]
    public async Task Handle_ReturnsEmptyItems_WhenUserHasNoTasks()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var db = factory.CreateContext();

        var handler = new ListMyTasksHandler(db);

        var result = await handler.Handle(
            new ListMyTasksQuery(ownerId, null, null, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(0, result.Value.TotalCount);
    }

    [Fact]
    public async Task Handle_FiltersByStatus()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Pending task", null, TaskItemStatus.Pending, null, UtcNow));
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Completed task", null, TaskItemStatus.Completed, null, UtcNow));
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        var result = await handler.Handle(
            new ListMyTasksQuery(ownerId, "completed", null, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.Single(result.Value!.Items);
        Assert.Equal("Completed task", result.Value.Items[0].Title);
    }

    [Fact]
    public async Task Handle_FiltersByDueBefore_ExcludingNullDueDates()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Due early", null, TaskItemStatus.Pending, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), UtcNow));
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Due late", null, TaskItemStatus.Pending, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc), UtcNow));
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "No due date", null, TaskItemStatus.Pending, null, UtcNow));
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        var result = await handler.Handle(
            new ListMyTasksQuery(ownerId, null, "2026-03-01T00:00:00Z", 1, 20),
            TestContext.Current.CancellationToken);

        Assert.Single(result.Value!.Items);
        Assert.Equal("Due early", result.Value.Items[0].Title);
    }

    [Fact]
    public async Task Handle_OrdersByIncompleteFirst_ThenDueDateAscendingNullsLast_ThenCreatedDescending()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();

        var t1 = UtcNow;
        var t2 = UtcNow.AddMinutes(1);
        var t3 = UtcNow.AddMinutes(2);
        var t4 = UtcNow.AddMinutes(3);

        // Seeded deliberately out of expected order.
        var completed = TaskItem.Create(ownerId, "Completed", null, TaskItemStatus.Completed, null, t1);
        var dueLate = TaskItem.Create(ownerId, "Due late", null, TaskItemStatus.Pending, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc), t2);
        var noDueOlder = TaskItem.Create(ownerId, "No due, older", null, TaskItemStatus.InProgress, null, t3);
        var noDueNewer = TaskItem.Create(ownerId, "No due, newer", null, TaskItemStatus.InProgress, null, t4);
        var dueEarly = TaskItem.Create(ownerId, "Due early", null, TaskItemStatus.Pending, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), t1);

        seedDb.Tasks.AddRange(completed, dueLate, noDueOlder, noDueNewer, dueEarly);
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        var result = await handler.Handle(
            new ListMyTasksQuery(ownerId, null, null, 1, 20),
            TestContext.Current.CancellationToken);

        var titles = result.Value!.Items.Select(i => i.Title).ToArray();

        Assert.Equal(
            new[] { "Due early", "Due late", "No due, newer", "No due, older", "Completed" },
            titles);
    }

    [Fact]
    public async Task Handle_AppliesPaging()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();
        for (var i = 0; i < 25; i++)
            seedDb.Tasks.Add(TaskItem.Create(ownerId, $"Task {i}", null, TaskItemStatus.Pending, null, UtcNow.AddMinutes(i)));
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        var page1 = await handler.Handle(new ListMyTasksQuery(ownerId, null, null, 1, 20), TestContext.Current.CancellationToken);
        var page2 = await handler.Handle(new ListMyTasksQuery(ownerId, null, null, 2, 20), TestContext.Current.CancellationToken);
        var page3 = await handler.Handle(new ListMyTasksQuery(ownerId, null, null, 3, 20), TestContext.Current.CancellationToken);

        Assert.Equal(20, page1.Value!.Items.Count);
        Assert.Equal(5, page2.Value!.Items.Count);
        Assert.Empty(page3.Value!.Items);
        Assert.Equal(25, page1.Value.TotalCount);
        Assert.Equal(25, page2.Value.TotalCount);
        Assert.Equal(25, page3.Value.TotalCount);
    }

    [Fact]
    public async Task Handle_DoesNotAttachOrTrackAnyEntity()
    {
        var (factory, ownerId) = await CreateFactoryWithUserAsync();
        using var _ = factory;
        await using var seedDb = factory.CreateContext();
        seedDb.Tasks.Add(TaskItem.Create(ownerId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow));
        await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = factory.CreateContext();
        var handler = new ListMyTasksHandler(db);

        await handler.Handle(new ListMyTasksQuery(ownerId, null, null, 1, 20), TestContext.Current.CancellationToken);

        Assert.Empty(db.ChangeTracker.Entries());
    }
}
