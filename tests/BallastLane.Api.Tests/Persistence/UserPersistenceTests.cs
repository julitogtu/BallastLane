using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Api.Tests.Persistence;

public class UserPersistenceTests
{
    private static readonly DateTime UtcNow = new(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveChanges_Throws_WhenNormalizedEmailAlreadyExists()
    {
        using var factory = new SqliteTestDbContextFactory();

        await using (var db = factory.CreateContext())
        {
            db.Users.Add(User.Register("duplicate@example.com", "hash-1", UtcNow));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var secondContext = factory.CreateContext();
        secondContext.Users.Add(User.Register("duplicate@example.com", "hash-2", UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(
            () => secondContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SaveChanges_Succeeds_ForDifferentNormalizedEmails()
    {
        using var factory = new SqliteTestDbContextFactory();
        await using var db = factory.CreateContext();

        db.Users.Add(User.Register("first@example.com", "hash-1", UtcNow));
        db.Users.Add(User.Register("second@example.com", "hash-2", UtcNow));

        var affected = await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, affected);
    }
}
