namespace BallastLane.Application.Users.Login;

public sealed record LoginUserResult(string AccessToken, DateTime ExpiresAtUtc);
