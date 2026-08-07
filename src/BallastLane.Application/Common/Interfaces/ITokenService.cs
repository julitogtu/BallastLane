using BallastLane.Domain.Users;

namespace BallastLane.Application.Common.Interfaces;

public interface ITokenService
{
    AccessToken GenerateToken(User user);
}

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);
