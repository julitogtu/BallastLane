using System.Globalization;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Domain.Tasks;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Tasks.List;

internal sealed class ListMyTasksHandler(IAppDbContext db) : IQueryHandler<ListMyTasksQuery, Result<ListMyTasksResult>>
{
    public async ValueTask<Result<ListMyTasksResult>> Handle(ListMyTasksQuery query, CancellationToken cancellationToken)
    {
        var statusFilter = query.Status is null
            ? (TaskItemStatus?)null
            : Enum.Parse<TaskItemStatus>(query.Status, ignoreCase: true);
        var dueBeforeUtc = query.DueBefore is null
            ? (DateTime?)null
            : DateTimeOffset.Parse(query.DueBefore, CultureInfo.InvariantCulture, DateTimeStyles.None).UtcDateTime;

        var filtered = db.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == query.UserId);

        if (statusFilter is not null)
            filtered = filtered.Where(t => t.Status == statusFilter);

        if (dueBeforeUtc is not null)
            filtered = filtered.Where(t => t.DueDateUtc != null && t.DueDateUtc < dueBeforeUtc);

        var totalCount = await filtered.CountAsync(cancellationToken);

        var items = await filtered
            .OrderByDescending(t => t.Status != TaskItemStatus.Completed)
            .ThenBy(t => t.DueDateUtc == null)
            .ThenBy(t => t.DueDateUtc)
            .ThenByDescending(t => t.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TaskSummaryResult(t.Id, t.Title, t.Status, t.DueDateUtc, t.CreatedAtUtc, t.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Result.Success(new ListMyTasksResult(items, query.Page, query.PageSize, totalCount));
    }
}
