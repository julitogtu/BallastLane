using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Domain.Users;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Users.Login;

internal sealed class LoginUserHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : ICommandHandler<LoginUserCommand, Result<LoginUserResult>>
{
    private const string InvalidCredentialsError = "Invalid email or password.";

    public async ValueTask<Result<LoginUserResult>> Handle(LoginUserCommand command, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);

        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(user.PasswordHash, command.Password))
            return Result.Failure<LoginUserResult>(InvalidCredentialsError);

        var token = tokenService.GenerateToken(user);

        return Result.Success(new LoginUserResult(token.Value, token.ExpiresAtUtc));
    }
}
