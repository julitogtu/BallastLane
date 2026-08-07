using System.Text;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BallastLane.Infrastructure.Authentication;

internal sealed class TokenService(IConfiguration configuration, TimeProvider clock) : ITokenService
{
    private static readonly JsonWebTokenHandler TokenHandler = new();

    public AccessToken GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? string.Empty));
        var now = clock.GetUtcNow();
        var expires = now.AddHours(1);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = configuration["Jwt:Issuer"],
            Audience = configuration["Jwt:Audience"],
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Email] = user.Email
            },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var token = TokenHandler.CreateToken(descriptor);

        return new AccessToken(token, expires.UtcDateTime);
    }
}
