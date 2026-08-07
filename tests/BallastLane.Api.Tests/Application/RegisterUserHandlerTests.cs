using BallastLane.Api.Tests.TestSupport;
using BallastLane.Application.Users.Register;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Application;

public class RegisterUserHandlerTests
{
    private static readonly DateTimeOffset UtcNow = new(2026, 8, 7, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_PersistsNormalizedUser_WithHashedPassword()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var handler = new RegisterUserHandler(db, new FakePasswordHasher(), new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new RegisterUserCommand("  MiXed@Example.COM  ", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);

        var stored = await db.Users.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("mixed@example.com", stored.Email);
        Assert.NotEqual("Password1", stored.PasswordHash);
        Assert.Equal("hashed:Password1", stored.PasswordHash);
        Assert.Equal(UtcNow.UtcDateTime, stored.CreatedAtUtc);
    }

    [Fact]
    public async Task Handle_ReturnsSuccessResult_WithUserIdAndNormalizedEmail()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        var handler = new RegisterUserHandler(db, new FakePasswordHasher(), new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new RegisterUserCommand("User@Example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("user@example.com", result.Value!.Email);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_WhenNormalizedEmailAlreadyExists()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();
        db.Users.Add(User.Register("existing@example.com", "hash", UtcNow.UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new RegisterUserHandler(db, new FakePasswordHasher(), new FixedTimeProvider(UtcNow));

        var result = await handler.Handle(
            new RegisterUserCommand("Existing@Example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Single(await db.Users.ToListAsync(TestContext.Current.CancellationToken));
    }
}
