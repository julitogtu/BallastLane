using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Tasks.Delete;

internal sealed class DeleteTaskHandler(IAppDbContext db) : ICommandHandler<DeleteTaskCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteTaskCommand command, CancellationToken cancellationToken)
    {
        var task = await db.Tasks
            .Where(t => t.Id == command.TaskId && t.UserId == command.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
            return Result.Failure("Task not found.");

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
