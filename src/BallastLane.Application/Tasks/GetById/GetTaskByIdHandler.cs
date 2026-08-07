using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Tasks.GetById;

internal sealed class GetTaskByIdHandler(IAppDbContext db) : IQueryHandler<GetTaskByIdQuery, Result<GetTaskByIdResult>>
{
    public async ValueTask<Result<GetTaskByIdResult>> Handle(GetTaskByIdQuery query, CancellationToken cancellationToken)
    {
        var task = await db.Tasks
            .AsNoTracking()
            .Where(t => t.Id == query.TaskId && t.UserId == query.UserId)
            .Select(t => new GetTaskByIdResult(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.DueDateUtc,
                t.CreatedAtUtc,
                t.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return task is null
            ? Result.Failure<GetTaskByIdResult>("Task not found.")
            : Result.Success(task);
    }
}
