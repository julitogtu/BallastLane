namespace BallastLane.Api.Contracts.Tasks;

public sealed record CreateTaskRequest(string Title, string? Description, string? Status, string? DueDate);
