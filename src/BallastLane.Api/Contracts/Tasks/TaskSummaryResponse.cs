using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Contracts.Tasks;

public sealed record TaskSummaryResponse(
    Guid Id,
    string Title,
    TaskItemStatus Status,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime UpdatedAt);
