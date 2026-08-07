using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Tasks.Update;

public sealed record UpdateTaskCommand(
    Guid UserId,
    Guid TaskId,
    Guid? BodyTaskId,
    string Title,
    string? Description,
    string Status,
    string? DueDate) : ICommand<Result<UpdateTaskResult>>;
