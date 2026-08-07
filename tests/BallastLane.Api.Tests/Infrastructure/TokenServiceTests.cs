using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Users;
using BallastLane.Infrastructure.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BallastLane.Api.Tests.Infrastructure;

public class TokenServiceTests
{
    private static IConfiguration BuildConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "BallastLane.Tests",
            ["Jwt:Audience"] = "BallastLane.Tests",
            ["Jwt:Key"] = "unit-test-signing-key-at-least-32-bytes-long!"
        })
        .Build();

    [Fact]
    public void GenerateToken_ProducesTokenContaining_StableUserId()
    {
        var user = User.Register("user@example.com", "hash", new DateTime(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc));
        var now = new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero);
        var service = new TokenService(BuildConfiguration(), new FixedTimeProvider(now));

        var token = service.GenerateToken(user);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.Value);
        var subClaim = jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value;

        Assert.Equal(user.Id.ToString(), subClaim);
    }

    [Fact]
    public void GenerateToken_SetsExpiration_InTheFuture()
    {
        var user = User.Register("user@example.com", "hash", new DateTime(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc));
        var now = new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero);
        var service = new TokenService(BuildConfiguration(), new FixedTimeProvider(now));

        var token = service.GenerateToken(user);

        Assert.True(token.ExpiresAtUtc > now.UtcDateTime);
    }
}
