using BallastLane.Application.Common;

namespace BallastLane.Api.Tests.Application;

public class OffsetDateTimeFormatTests
{
    [Theory]
    [InlineData("2026-12-25T00:00:00Z")]
    [InlineData("2026-12-25T00:00:00+02:00")]
    [InlineData("2026-12-25T00:00:00-05:00")]
    public void IsValid_ReturnsTrue_ForExplicitOffset(string value)
    {
        Assert.True(OffsetDateTimeFormat.IsValid(value));
    }

    [Theory]
    [InlineData("2026-12-25T00:00:00")]
    [InlineData("not-a-date")]
    [InlineData("2026-12-25")]
    public void IsValid_ReturnsFalse_ForMissingOffsetOrInvalid(string value)
    {
        Assert.False(OffsetDateTimeFormat.IsValid(value));
    }
}
