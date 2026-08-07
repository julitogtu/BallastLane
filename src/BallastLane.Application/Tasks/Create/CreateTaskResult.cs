using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks.Create;

public sealed record CreateTaskResult(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDateUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
