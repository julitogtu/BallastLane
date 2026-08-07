using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Tasks.List;

public sealed record ListMyTasksQuery(
    Guid UserId,
    string? Status,
    string? DueBefore,
    int Page,
    int PageSize) : IQuery<Result<ListMyTasksResult>>;
