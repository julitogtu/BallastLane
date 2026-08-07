using System.Globalization;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Domain.Tasks;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Tasks.Update;

internal sealed class UpdateTaskHandler(IAppDbContext db, TimeProvider clock)
    : ICommandHandler<UpdateTaskCommand, Result<UpdateTaskResult>>
{
    public async ValueTask<Result<UpdateTaskResult>> Handle(UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        var task = await db.Tasks
            .Where(t => t.Id == command.TaskId && t.UserId == command.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
            return Result.Failure<UpdateTaskResult>("Task not found.");

        var status = Enum.Parse<TaskItemStatus>(command.Status, ignoreCase: true);
        var dueDateUtc = command.DueDate is null
            ? (DateTime?)null
            : DateTimeOffset.Parse(command.DueDate, CultureInfo.InvariantCulture, DateTimeStyles.None).UtcDateTime;
        var now = clock.GetUtcNow().UtcDateTime;

        task.UpdateDetails(command.Title, command.Description, status, dueDateUtc, now);

        await db.SaveChangesAsync(cancellationToken);

        return Result.Success(new UpdateTaskResult(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc));
    }
}
