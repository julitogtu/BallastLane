using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Tasks.Create;

public sealed record CreateTaskCommand(
    Guid UserId,
    string Title,
    string? Description,
    string? Status,
    string? DueDate) : ICommand<Result<CreateTaskResult>>;
