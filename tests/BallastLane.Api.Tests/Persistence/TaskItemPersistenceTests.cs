using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Persistence;

public class TaskItemPersistenceTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveChanges_Throws_WhenUserIdDoesNotReferenceAnExistingUser()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        db.Tasks.Add(TaskItem.Create(Guid.NewGuid(), "Buy milk", null, TaskItemStatus.Pending, null, UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(
            () => db.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SaveChanges_Succeeds_WhenUserIdReferencesAnExistingUser()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var user = User.Register("owner@example.com", "hash", UtcNow);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        db.Tasks.Add(TaskItem.Create(user.Id, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow));
        var affected = await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, affected);
    }

    [Fact]
    public async Task Tasks_AreFilteredByUserId_WhenQueried()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var owner = User.Register("owner@example.com", "hash", UtcNow);
        var other = User.Register("other@example.com", "hash", UtcNow);
        db.Users.AddRange(owner, other);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        db.Tasks.Add(TaskItem.Create(owner.Id, "Owner task", null, TaskItemStatus.Pending, null, UtcNow));
        db.Tasks.Add(TaskItem.Create(other.Id, "Other task", null, TaskItemStatus.Pending, null, UtcNow));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var ownerTasks = await db.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == owner.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Single(ownerTasks);
        Assert.Equal("Owner task", ownerTasks[0].Title);
    }

    [Fact]
    public async Task GetById_ReturnsNothing_WhenTaskIdMatchesButOwnerDoesNot()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var owner = User.Register("owner@example.com", "hash", UtcNow);
        var other = User.Register("other@example.com", "hash", UtcNow);
        db.Users.AddRange(owner, other);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var task = TaskItem.Create(owner.Id, "Owner task", null, TaskItemStatus.Pending, null, UtcNow);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var found = await db.Tasks
            .AsNoTracking()
            .Where(t => t.Id == task.Id && t.UserId == other.Id)
            .FirstOrDefaultAsync(TestContext.Current.CancellationToken);

        Assert.Null(found);
    }

    [Fact]
    public async Task GetById_ReturnsTask_WhenIdAndOwnerBothMatch()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var owner = User.Register("owner@example.com", "hash", UtcNow);
        db.Users.Add(owner);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var task = TaskItem.Create(owner.Id, "Owner task", null, TaskItemStatus.Pending, null, UtcNow);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var found = await db.Tasks
            .AsNoTracking()
            .Where(t => t.Id == task.Id && t.UserId == owner.Id)
            .FirstOrDefaultAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(found);
        Assert.Equal("Owner task", found.Title);
    }

    [Fact]
    public async Task ListTasks_OnlyReturnsRowsForTheFilteredOwner_NotOtherUsersRows()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var owner = User.Register("owner@example.com", "hash", UtcNow);
        var other = User.Register("other@example.com", "hash", UtcNow);
        db.Users.AddRange(owner, other);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        db.Tasks.Add(TaskItem.Create(owner.Id, "Owner task 1", null, TaskItemStatus.Pending, null, UtcNow));
        db.Tasks.Add(TaskItem.Create(owner.Id, "Owner task 2", null, TaskItemStatus.Completed, null, UtcNow));
        db.Tasks.Add(TaskItem.Create(other.Id, "Other task 1", null, TaskItemStatus.Pending, null, UtcNow));
        db.Tasks.Add(TaskItem.Create(other.Id, "Other task 2", null, TaskItemStatus.Completed, null, UtcNow));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var ownerTasks = await db.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == owner.Id)
            .Select(t => t.Title)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, ownerTasks.Count);
        Assert.All(ownerTasks, title => Assert.StartsWith("Owner", title));
    }

    [Fact]
    public async Task UpdateDetails_PersistsChanges_AcrossNewDbContextInstances()
    {
        using var factory = new SqliteTestDbContextFactory();
        Guid taskId;

        await using (var db = factory.CreateContext())
        {
            var owner = User.Register("owner@example.com", "hash", UtcNow);
            db.Users.Add(owner);
            var task = TaskItem.Create(owner.Id, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
            db.Tasks.Add(task);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            taskId = task.Id;
        }

        var updatedAt = UtcNow.AddDays(1);
        await using (var db = factory.CreateContext())
        {
            var task = await db.Tasks.FindAsync([taskId], TestContext.Current.CancellationToken);
            task!.UpdateDetails("Buy bread", "Wholegrain", TaskItemStatus.InProgress, null, updatedAt);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var verifyDb = factory.CreateContext())
        {
            var stored = await verifyDb.Tasks
                .AsNoTracking()
                .FirstAsync(t => t.Id == taskId, TestContext.Current.CancellationToken);

            Assert.Equal("Buy bread", stored.Title);
            Assert.Equal("Wholegrain", stored.Description);
            Assert.Equal(TaskItemStatus.InProgress, stored.Status);
            Assert.Equal(updatedAt, stored.UpdatedAtUtc);
            Assert.Equal(UtcNow, stored.CreatedAtUtc);
        }
    }
}
