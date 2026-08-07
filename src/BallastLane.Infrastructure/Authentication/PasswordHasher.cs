using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace BallastLane.Infrastructure.Authentication;

internal sealed class PasswordHasher : IPasswordHasher
{
    private static readonly Microsoft.AspNetCore.Identity.PasswordHasher<User> Hasher = new();

    public string Hash(string password) => Hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        Hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
