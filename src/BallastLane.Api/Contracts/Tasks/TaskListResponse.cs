namespace BallastLane.Api.Contracts.Tasks;

public sealed record TaskListResponse(
    IReadOnlyList<TaskSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
