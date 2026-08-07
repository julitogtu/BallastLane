using System.Security.Claims;
using BallastLane.Application.Common.Interfaces;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BallastLane.Api.Common;

internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            var value = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(value, out var userId))
                throw new InvalidOperationException("The authenticated request is missing a valid user identifier claim.");

            return userId;
        }
    }
}
