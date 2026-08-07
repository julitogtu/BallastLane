using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks.Update;

public sealed record UpdateTaskResult(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDateUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
