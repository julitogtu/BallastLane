using BallastLane.Application.Common;
using BallastLane.Domain.Tasks;
using FluentValidation;

namespace BallastLane.Application.Tasks.Create;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .Must(t => t.Trim().Length <= 200)
            .WithMessage("Title must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .When(x => x.Description is not null);

        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<TaskItemStatus>(s, ignoreCase: true, out _))
            .WithMessage("Status is not a supported value.")
            .When(x => x.Status is not null);

        RuleFor(x => x.DueDate)
            .Must(OffsetDateTimeFormat.IsValid)
            .WithMessage("Due date must be a valid date and time that includes a UTC offset.")
            .When(x => x.DueDate is not null);
    }
}
