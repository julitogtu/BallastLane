using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks.List;

public sealed record TaskSummaryResult(
    Guid Id,
    string Title,
    TaskItemStatus Status,
    DateTime? DueDateUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
