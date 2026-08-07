using BallastLane.Api.Extensions;

namespace BallastLane.Api.Endpoints;

public sealed class PingEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/ping", () => TypedResults.Ok(new { status = "ok" }))
            .WithName("Ping")
            .WithTags("Ping");
    }
}
