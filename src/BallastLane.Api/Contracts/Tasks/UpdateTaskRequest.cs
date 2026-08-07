namespace BallastLane.Api.Contracts.Tasks;

public sealed record UpdateTaskRequest(Guid? Id, string Title, string? Description, string Status, string? DueDate);
