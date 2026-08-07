using BallastLane.Domain.Users;

namespace BallastLane.Api.Tests.Domain;

public class UserTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Register_NormalizesEmail_TrimAndLowercase()
    {
        var user = User.Register("  MiXed.Case@Example.COM  ", "hash", UtcNow);

        Assert.Equal("mixed.case@example.com", user.Email);
    }

    [Fact]
    public void Register_SetsPasswordHash()
    {
        var user = User.Register("user@example.com", "hashed-value", UtcNow);

        Assert.Equal("hashed-value", user.PasswordHash);
    }

    [Fact]
    public void Register_SetsCreatedAtUtc_FromProvidedClock()
    {
        var user = User.Register("user@example.com", "hash", UtcNow);

        Assert.Equal(UtcNow, user.CreatedAtUtc);
    }

    [Fact]
    public void Register_AssignsNonEmptyId()
    {
        var user = User.Register("user@example.com", "hash", UtcNow);

        Assert.NotEqual(Guid.Empty, user.Id);
    }

    [Fact]
    public void Register_GeneratesUniqueId_PerCall()
    {
        var first = User.Register("user@example.com", "hash", UtcNow);
        var second = User.Register("user@example.com", "hash", UtcNow);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_Throws_WhenEmailIsEmptyOrWhitespace(string email)
    {
        Assert.Throws<ArgumentException>(() => User.Register(email, "hash", UtcNow));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_Throws_WhenPasswordHashIsEmptyOrWhitespace(string passwordHash)
    {
        Assert.Throws<ArgumentException>(() => User.Register("user@example.com", passwordHash, UtcNow));
    }

    [Fact]
    public void NormalizeEmail_TrimsAndLowercases()
    {
        Assert.Equal("someone@example.com", User.NormalizeEmail("  Someone@Example.COM  "));
    }
}
