using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Users.Register;

public sealed record RegisterUserCommand(string Email, string Password) : ICommand<Result<RegisterUserResult>>;
