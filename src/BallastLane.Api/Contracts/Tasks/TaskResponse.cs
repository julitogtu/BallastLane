using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Contracts.Tasks;

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDate,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
