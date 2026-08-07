using BallastLane.Application.Tasks.Update;

namespace BallastLane.Api.Tests.Application;

public class UpdateTaskCommandValidatorTests
{
    private readonly UpdateTaskCommandValidator _validator = new();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid TaskId = Guid.NewGuid();

    [Fact]
    public async Task Validate_Succeeds_ForValidCommand()
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, "Buy milk", "2%", "InProgress", null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Validate_Fails_ForEmptyOrWhitespaceTitle(string title)
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, title, null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskCommand.Title));
    }

    [Fact]
    public async Task Validate_Fails_WhenTitleExceedsMaximumLength()
    {
        var title = new string('a', 201);

        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, title, null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskCommand.Title));
    }

    [Fact]
    public async Task Validate_Fails_WhenDescriptionExceedsMaximumLength()
    {
        var description = new string('a', 2001);

        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, "Buy milk", description, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskCommand.Description));
    }

    [Theory]
    [InlineData("")]
    [InlineData("bogus")]
    public async Task Validate_Fails_ForMissingOrUnsupportedStatus(string status)
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, "Buy milk", null, status, null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskCommand.Status));
    }

    [Theory]
    [InlineData("2026-12-25T00:00:00")]
    [InlineData("not-a-date")]
    public async Task Validate_Fails_ForDueDateWithoutOffsetOrInvalid(string dueDate)
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, "Buy milk", null, "Pending", dueDate),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTaskCommand.DueDate));
    }

    [Fact]
    public async Task Validate_Succeeds_WhenBodyTaskIdIsNull()
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, null, "Buy milk", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Succeeds_WhenBodyTaskIdMatchesRouteTaskId()
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, TaskId, "Buy milk", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Fails_WhenBodyTaskIdConflictsWithRouteTaskId()
    {
        var result = await _validator.ValidateAsync(
            new UpdateTaskCommand(UserId, TaskId, Guid.NewGuid(), "Buy milk", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
    }
}
