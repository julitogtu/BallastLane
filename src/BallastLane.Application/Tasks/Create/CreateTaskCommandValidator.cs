using System.Globalization;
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
            .Must(BeAnOffsetDateTime)
            .WithMessage("Due date must be a valid date and time that includes a UTC offset.")
            .When(x => x.DueDate is not null);
    }

    private static bool BeAnOffsetDateTime(string? value) =>
        value is not null
        && HasExplicitOffset(value)
        && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    // DateTimeOffset.TryParse silently assumes the local offset when none is present in the
    // source text, so offset presence must be checked against the raw string, not the parsed value.
    private static bool HasExplicitOffset(string value)
    {
        var trimmed = value.Trim();

        if (trimmed.EndsWith('Z') || trimmed.EndsWith('z'))
            return true;

        if (trimmed.Length < 6)
            return false;

        var tail = trimmed[^6..];
        return (tail[0] == '+' || tail[0] == '-') && tail[3] == ':';
    }
}
