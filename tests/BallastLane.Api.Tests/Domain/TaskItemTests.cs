using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Tests.Domain;

public class TaskItemTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SetsCoreFields()
    {
        var task = TaskItem.Create(UserId, "Buy milk", "2%", TaskItemStatus.Pending, null, UtcNow);

        Assert.Equal(UserId, task.UserId);
        Assert.Equal("Buy milk", task.Title);
        Assert.Equal("2%", task.Description);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Null(task.DueDateUtc);
    }

    [Fact]
    public void Create_TrimsTitle()
    {
        var task = TaskItem.Create(UserId, "  Buy milk  ", null, TaskItemStatus.Pending, null, UtcNow);

        Assert.Equal("Buy milk", task.Title);
    }

    [Fact]
    public void Create_SetsCreatedAndUpdatedTimestamps_ToProvidedClock()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        Assert.Equal(UtcNow, task.CreatedAtUtc);
        Assert.Equal(UtcNow, task.UpdatedAtUtc);
    }

    [Fact]
    public void Create_AssignsNonEmptyId()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        Assert.NotEqual(Guid.Empty, task.Id);
    }

    [Fact]
    public void Create_GeneratesUniqueId_PerCall()
    {
        var first = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var second = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Create_AcceptsOptionalDueDate()
    {
        var due = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc);

        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, due, UtcNow);

        Assert.Equal(due, task.DueDateUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenTitleIsEmptyOrWhitespace(string title)
    {
        Assert.Throws<ArgumentException>(() => TaskItem.Create(UserId, title, null, TaskItemStatus.Pending, null, UtcNow));
    }

    [Fact]
    public void Create_Throws_WhenTitleExceedsMaximumLength()
    {
        var title = new string('a', 201);

        Assert.Throws<ArgumentException>(() => TaskItem.Create(UserId, title, null, TaskItemStatus.Pending, null, UtcNow));
    }

    [Fact]
    public void Create_Allows_TitleAtMaximumLength()
    {
        var title = new string('a', 200);

        var task = TaskItem.Create(UserId, title, null, TaskItemStatus.Pending, null, UtcNow);

        Assert.Equal(200, task.Title.Length);
    }

    [Fact]
    public void Create_Throws_WhenDescriptionExceedsMaximumLength()
    {
        var description = new string('a', 2001);

        Assert.Throws<ArgumentException>(() => TaskItem.Create(UserId, "Buy milk", description, TaskItemStatus.Pending, null, UtcNow));
    }

    [Fact]
    public void Create_Allows_DescriptionAtMaximumLength()
    {
        var description = new string('a', 2000);

        var task = TaskItem.Create(UserId, "Buy milk", description, TaskItemStatus.Pending, null, UtcNow);

        Assert.Equal(2000, task.Description!.Length);
    }

    [Fact]
    public void Create_Throws_WhenStatusIsNotADefinedEnumValue()
    {
        var invalidStatus = (TaskItemStatus)999;

        Assert.Throws<ArgumentException>(() => TaskItem.Create(UserId, "Buy milk", null, invalidStatus, null, UtcNow));
    }

    private static readonly DateTime UpdatedAt = UtcNow.AddDays(1);

    [Fact]
    public void UpdateDetails_ChangesTitleDescriptionDueDate()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var due = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc);

        task.UpdateDetails("Buy bread", "Wholegrain", TaskItemStatus.Pending, due, UpdatedAt);

        Assert.Equal("Buy bread", task.Title);
        Assert.Equal("Wholegrain", task.Description);
        Assert.Equal(due, task.DueDateUtc);
    }

    [Fact]
    public void UpdateDetails_TrimsTitle()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        task.UpdateDetails("  Buy bread  ", null, TaskItemStatus.Pending, null, UpdatedAt);

        Assert.Equal("Buy bread", task.Title);
    }

    [Fact]
    public void UpdateDetails_ChangesUpdatedAtUtc_ButNotCreatedAtUtc()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        task.UpdateDetails("Buy bread", null, TaskItemStatus.Pending, null, UpdatedAt);

        Assert.Equal(UtcNow, task.CreatedAtUtc);
        Assert.Equal(UpdatedAt, task.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_DoesNotChangeOwnerOrId()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var originalId = task.Id;

        task.UpdateDetails("Buy bread", null, TaskItemStatus.Pending, null, UpdatedAt);

        Assert.Equal(UserId, task.UserId);
        Assert.Equal(originalId, task.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateDetails_Throws_WhenTitleIsEmptyOrWhitespace(string title)
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);

        Assert.Throws<ArgumentException>(() => task.UpdateDetails(title, null, TaskItemStatus.Pending, null, UpdatedAt));
    }

    [Fact]
    public void UpdateDetails_Throws_WhenTitleExceedsMaximumLength()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var title = new string('a', 201);

        Assert.Throws<ArgumentException>(() => task.UpdateDetails(title, null, TaskItemStatus.Pending, null, UpdatedAt));
    }

    [Fact]
    public void UpdateDetails_Throws_WhenDescriptionExceedsMaximumLength()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var description = new string('a', 2001);

        Assert.Throws<ArgumentException>(() => task.UpdateDetails("Buy milk", description, TaskItemStatus.Pending, null, UpdatedAt));
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Pending, TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Pending, TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.Completed)]
    public void UpdateDetails_Allows_PermittedTransitions(TaskItemStatus from, TaskItemStatus to)
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, from, null, UtcNow);

        task.UpdateDetails("Buy milk", null, to, null, UpdatedAt);

        Assert.Equal(to, task.Status);
    }

    [Theory]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.Pending)]
    public void UpdateDetails_Throws_ForDisallowedTransitions(TaskItemStatus from, TaskItemStatus to)
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, from, null, UtcNow);

        Assert.Throws<TaskStatusTransitionException>(() => task.UpdateDetails("Buy milk", null, to, null, UpdatedAt));
    }

    [Fact]
    public void UpdateDetails_Throws_WhenStatusIsNotADefinedEnumValue()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, TaskItemStatus.Pending, null, UtcNow);
        var invalidStatus = (TaskItemStatus)999;

        Assert.Throws<ArgumentException>(() => task.UpdateDetails("Buy milk", null, invalidStatus, null, UpdatedAt));
    }
}
