using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Domain.Users;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Users.Register;

internal sealed class RegisterUserHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    TimeProvider clock) : ICommandHandler<RegisterUserCommand, Result<RegisterUserResult>>
{
    public async ValueTask<Result<RegisterUserResult>> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);

        var emailAlreadyExists = await db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailAlreadyExists)
            return Result.Failure<RegisterUserResult>("A user with this email already exists.");

        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Register(command.Email, passwordHash, clock.GetUtcNow().UtcDateTime);

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The application-level check above closes the common case; this catch covers the
            // race where two requests pass that check concurrently. Email is the only unique
            // constraint on this entity, so any insert failure here means a duplicate.
            return Result.Failure<RegisterUserResult>("A user with this email already exists.");
        }

        return Result.Success(new RegisterUserResult(user.Id, user.Email));
    }
}
