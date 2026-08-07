using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Extensions;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Application.Tasks.Create;
using BallastLane.Application.Tasks.Delete;
using BallastLane.Application.Tasks.GetById;
using BallastLane.Application.Tasks.List;
using BallastLane.Application.Tasks.Update;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BallastLane.Api.Endpoints;

public sealed class TasksEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks")
            .WithTags("Tasks")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", ListMyTasks)
            .WithName("ListMyTasks")
            .WithSummary("List tasks owned by the authenticated user")
            .Produces<TaskListResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("/", CreateTask)
            .WithName("CreateTask")
            .WithSummary("Create a task owned by the authenticated user")
            .Produces<TaskResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapGet("/{taskId}", GetTaskById)
            .WithName("GetTaskById")
            .WithSummary("Retrieve a task owned by the authenticated user")
            .Produces<TaskResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapPut("/{taskId}", UpdateTask)
            .WithName("UpdateTask")
            .WithSummary("Update a task owned by the authenticated user")
            .Produces<TaskResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapDelete("/{taskId}", DeleteTask)
            .WithName("DeleteTask")
            .WithSummary("Delete a task owned by the authenticated user")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<TaskListResponse>> ListMyTasks(
        [AsParameters] ListTasksRequest request,
        ICurrentUser currentUser,
        ISender sender,
        CancellationToken ct)
    {
        var query = new ListMyTasksQuery(currentUser.UserId, request.Status, request.DueBefore, request.Page, request.PageSize);
        var result = await sender.Send(query, ct);
        var value = result.Value!;

        var response = new TaskListResponse(
            value.Items
                .Select(t => new TaskSummaryResponse(t.Id, t.Title, t.Status, t.DueDateUtc, t.CreatedAtUtc, t.UpdatedAtUtc))
                .ToList(),
            value.Page,
            value.PageSize,
            value.TotalCount);

        return TypedResults.Ok(response);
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

    private static async Task<Results<Ok<TaskResponse>, NotFound>> GetTaskById(
        Guid taskId,
        ICurrentUser currentUser,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetTaskByIdQuery(currentUser.UserId, taskId), ct);

        if (!result.IsSuccess)
            return TypedResults.NotFound();

        var task = result.Value!;
        var response = new TaskResponse(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<TaskResponse>, NotFound>> UpdateTask(
        Guid taskId,
        UpdateTaskRequest request,
        ICurrentUser currentUser,
        ISender sender,
        CancellationToken ct)
    {
        var command = new UpdateTaskCommand(
            currentUser.UserId,
            taskId,
            request.Id,
            request.Title,
            request.Description,
            request.Status,
            request.DueDate);
        var result = await sender.Send(command, ct);

        if (!result.IsSuccess)
            return TypedResults.NotFound();

        var task = result.Value!;
        var response = new TaskResponse(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteTask(
        Guid taskId,
        ICurrentUser currentUser,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new DeleteTaskCommand(currentUser.UserId, taskId), ct);

        return result.IsSuccess
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
    }
}
