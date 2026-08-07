using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Extensions;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Application.Tasks.Create;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BallastLane.Api.Endpoints;

public sealed class TasksEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks")
            .WithTags("Tasks")
            .RequireAuthorization();

        // Placeholder anchoring the /api/tasks auth gate required by PRD-001; PRD-004 replaces this stub with the real list endpoint.
        group.MapGet("/", () => TypedResults.NoContent())
            .WithName("TasksPlaceholder")
            .ExcludeFromDescription();

        group.MapPost("/", CreateTask)
            .WithName("CreateTask")
            .WithSummary("Create a task owned by the authenticated user")
            .Produces<TaskResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
    }

    private static async Task<Created<TaskResponse>> CreateTask(
        CreateTaskRequest request,
        ICurrentUser currentUser,
        ISender sender,
        CancellationToken ct)
    {
        var command = new CreateTaskCommand(currentUser.UserId, request.Title, request.Description, request.Status, request.DueDate);
        var result = await sender.Send(command, ct);
        var task = result.Value!;

        var response = new TaskResponse(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc);

        return TypedResults.Created($"/api/tasks/{response.Id}", response);
    }
}
