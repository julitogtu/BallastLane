using BallastLane.Application.Common;
using BallastLane.Domain.Tasks;
using FluentValidation;

namespace BallastLane.Application.Tasks.List;

public sealed class ListMyTasksQueryValidator : AbstractValidator<ListMyTasksQuery>
{
    public ListMyTasksQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<TaskItemStatus>(s, ignoreCase: true, out _))
            .WithMessage("Status is not a supported value.")
            .When(x => x.Status is not null);

        RuleFor(x => x.DueBefore)
            .Must(OffsetDateTimeFormat.IsValid)
            .WithMessage("dueBefore must be a valid date and time that includes a UTC offset.")
            .When(x => x.DueBefore is not null);
    }
}
