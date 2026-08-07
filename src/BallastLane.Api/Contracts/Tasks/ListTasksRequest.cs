namespace BallastLane.Api.Contracts.Tasks;

public sealed record ListTasksRequest(string? Status, string? DueBefore, int Page = 1, int PageSize = 20);
