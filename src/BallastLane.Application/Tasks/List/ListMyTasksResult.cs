namespace BallastLane.Application.Tasks.List;

public sealed record ListMyTasksResult(
    IReadOnlyList<TaskSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount);
