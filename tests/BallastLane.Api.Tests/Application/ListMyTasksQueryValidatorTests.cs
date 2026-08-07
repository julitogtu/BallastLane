using BallastLane.Application.Tasks.List;

namespace BallastLane.Api.Tests.Application;

public class ListMyTasksQueryValidatorTests
{
    private readonly ListMyTasksQueryValidator _validator = new();
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task Validate_Succeeds_ForDefaultQuery()
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, null, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_Fails_ForInvalidPage(int page)
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, null, page, 20),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ListMyTasksQuery.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task Validate_Fails_ForInvalidPageSize(int pageSize)
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, null, 1, pageSize),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ListMyTasksQuery.PageSize));
    }

    [Fact]
    public async Task Validate_Succeeds_ForMaximumPageSize()
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, null, 1, 100),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_Fails_ForUnsupportedStatus()
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, "bogus", null, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ListMyTasksQuery.Status));
    }

    [Theory]
    [InlineData("2026-12-25T00:00:00")]
    [InlineData("not-a-date")]
    public async Task Validate_Fails_ForDueBeforeWithoutOffsetOrInvalid(string dueBefore)
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, dueBefore, 1, 20),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ListMyTasksQuery.DueBefore));
    }

    [Fact]
    public async Task Validate_Succeeds_ForDueBeforeWithExplicitOffset()
    {
        var result = await _validator.ValidateAsync(
            new ListMyTasksQuery(UserId, null, "2026-12-25T00:00:00Z", 1, 20),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }
}
