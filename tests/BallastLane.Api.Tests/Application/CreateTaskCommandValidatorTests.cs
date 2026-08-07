using BallastLane.Application.Tasks.Create;

namespace BallastLane.Api.Tests.Application;

public class CreateTaskCommandValidatorTests
{
    private readonly CreateTaskCommandValidator _validator = new();
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task Validate_Succeeds_ForMinimumValidCommand()
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Validate_Fails_ForEmptyOrWhitespaceTitle(string title)
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, title, null, null, null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTaskCommand.Title));
    }

    [Fact]
    public async Task Validate_Fails_WhenTitleExceedsMaximumLength()
    {
        var title = new string('a', 201);

        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, title, null, null, null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTaskCommand.Title));
    }

    [Fact]
    public async Task Validate_Succeeds_WhenTitleAtMaximumLength()
    {
        var title = new string('a', 200);

        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, title, null, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Fails_WhenDescriptionExceedsMaximumLength()
    {
        var description = new string('a', 2001);

        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", description, null, null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTaskCommand.Description));
    }

    [Fact]
    public async Task Validate_Succeeds_WhenDescriptionAtMaximumLength()
    {
        var description = new string('a', 2000);

        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", description, null, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Succeeds_ForSuppliedStatusAndDueDate()
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", "2%", "InProgress", DateTimeOffset.UtcNow.ToString("o")),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Fails_ForUnsupportedStatus()
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", null, "bogus", null),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTaskCommand.Status));
    }

    [Theory]
    [InlineData("inProgress")]
    [InlineData("INPROGRESS")]
    [InlineData("pending")]
    [InlineData("completed")]
    public async Task Validate_Succeeds_ForSupportedStatus_CaseInsensitive(string status)
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", null, status, null),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("2026-12-25T00:00:00")]
    [InlineData("not-a-date")]
    [InlineData("2026-12-25")]
    public async Task Validate_Fails_ForDueDateWithoutOffsetOrInvalid(string dueDate)
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", null, null, dueDate),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTaskCommand.DueDate));
    }

    [Theory]
    [InlineData("2026-12-25T00:00:00Z")]
    [InlineData("2026-12-25T00:00:00+02:00")]
    [InlineData("2026-12-25T00:00:00-05:00")]
    public async Task Validate_Succeeds_ForDueDateWithExplicitOffset(string dueDate)
    {
        var result = await _validator.ValidateAsync(
            new CreateTaskCommand(UserId, "Buy milk", null, null, dueDate),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }
}
