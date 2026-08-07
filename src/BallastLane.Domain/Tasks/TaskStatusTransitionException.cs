namespace BallastLane.Domain.Tasks;

public sealed class TaskStatusTransitionException(TaskItemStatus from, TaskItemStatus to)
    : Exception($"Cannot transition task status from '{from}' to '{to}'.")
{
    public TaskItemStatus From { get; } = from;
    public TaskItemStatus To { get; } = to;
}
