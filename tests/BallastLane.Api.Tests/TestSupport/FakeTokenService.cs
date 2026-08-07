using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Users;

namespace BallastLane.Api.Tests.TestSupport;

public sealed class FakeTokenService : ITokenService
{
    public AccessToken GenerateToken(User user) => new($"token-for:{user.Id}", DateTime.UtcNow.AddHours(1));
}
