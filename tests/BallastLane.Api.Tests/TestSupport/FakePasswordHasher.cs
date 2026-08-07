using BallastLane.Application.Common.Interfaces;

namespace BallastLane.Api.Tests.TestSupport;

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";

    public bool Verify(string passwordHash, string password) => passwordHash == $"hashed:{password}";
}
