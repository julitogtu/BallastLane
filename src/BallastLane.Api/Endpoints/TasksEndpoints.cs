using BallastLane.Api.Extensions;

namespace BallastLane.Api.Endpoints;

// Placeholder anchoring the /api/tasks auth gate required by PRD-001; PRD-002+ replace this stub with real task endpoints.
public sealed class TasksEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks")
            .WithTags("Tasks")
            .RequireAuthorization();

        group.MapGet("/", () => TypedResults.NoContent())
            .WithName("TasksPlaceholder")
            .ExcludeFromDescription();
    }
}
