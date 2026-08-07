using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks.GetById;

public sealed record GetTaskByIdResult(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDateUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
