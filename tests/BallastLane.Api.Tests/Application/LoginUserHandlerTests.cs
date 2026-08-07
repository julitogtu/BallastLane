using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Users.Login;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Application;

public class LoginUserHandlerTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<SqliteTestDbContextFactory> SeedUserAsync(string email, string rawPassword)
    {
        var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        var hasher = new FakePasswordHasher();
        db.Users.Add(User.Register(email, hasher.Hash(rawPassword), UtcNow));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return factory;
    }

    [Fact]
    public async Task Handle_ReturnsToken_WhenCredentialsAreValid()
    {
        using var factory = await SeedUserAsync("user@example.com", "Password1");
        await using var db = factory.CreateContext();

        var handler = new LoginUserHandler(db, new FakePasswordHasher(), new FakeTokenService());

        var result = await handler.Handle(
            new LoginUserCommand("User@Example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Value!.AccessToken));
        Assert.True(result.Value.ExpiresAtUtc > UtcNow);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForUnknownEmail()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var handler = new LoginUserHandler(db, new FakePasswordHasher(), new FakeTokenService());

        var result = await handler.Handle(
            new LoginUserCommand("unknown@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_ForWrongPassword()
    {
        using var factory = await SeedUserAsync("user@example.com", "Password1");
        await using var db = factory.CreateContext();

        var handler = new LoginUserHandler(db, new FakePasswordHasher(), new FakeTokenService());

        var result = await handler.Handle(
            new LoginUserCommand("user@example.com", "WrongPassword"),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ReturnsIdenticalFailure_ForUnknownEmailAndWrongPassword()
    {
        using var factory = await SeedUserAsync("user@example.com", "Password1");
        await using var db = factory.CreateContext();

        var handler = new LoginUserHandler(db, new FakePasswordHasher(), new FakeTokenService());

        var unknownEmailResult = await handler.Handle(
            new LoginUserCommand("unknown@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var wrongPasswordResult = await handler.Handle(
            new LoginUserCommand("user@example.com", "WrongPassword"),
            TestContext.Current.CancellationToken);

        Assert.Equal(unknownEmailResult.Errors, wrongPasswordResult.Errors);
    }
}
