using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Users.Login;

public sealed record LoginUserCommand(string Email, string Password) : ICommand<Result<LoginUserResult>>;
