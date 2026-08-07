using System.Globalization;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Domain.Tasks;
using Mediator;

namespace BallastLane.Application.Tasks.Create;

internal sealed class CreateTaskHandler(IAppDbContext db, TimeProvider clock)
    : ICommandHandler<CreateTaskCommand, Result<CreateTaskResult>>
{
    public async ValueTask<Result<CreateTaskResult>> Handle(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var status = command.Status is null
            ? TaskItemStatus.Pending
            : Enum.Parse<TaskItemStatus>(command.Status, ignoreCase: true);
        var dueDateUtc = command.DueDate is null
            ? (DateTime?)null
            : DateTimeOffset.Parse(command.DueDate, CultureInfo.InvariantCulture, DateTimeStyles.None).UtcDateTime;

        var task = TaskItem.Create(command.UserId, command.Title, command.Description, status, dueDateUtc, now);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success(new CreateTaskResult(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc));
    }
}
