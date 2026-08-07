using BallastLane.Domain.Common;

namespace BallastLane.Domain.Tasks;

public sealed class TaskItem : Entity
{
    private const int TitleMaxLength = 200;
    private const int DescriptionMaxLength = 2000;

    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateTime? DueDateUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private TaskItem()
    {
    }

    public static TaskItem Create(
        Guid userId,
        string title,
        string? description,
        TaskItemStatus status,
        DateTime? dueDateUtc,
        DateTime createdAtUtc)
    {
        var trimmedTitle = ValidateAndTrimTitle(title);
        ValidateDescription(description);
        ValidateStatus(status);

        return new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = trimmedTitle,
            Description = description,
            Status = status,
            DueDateUtc = dueDateUtc,
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = createdAtUtc
        };
    }

    public void UpdateDetails(
        string title,
        string? description,
        TaskItemStatus status,
        DateTime? dueDateUtc,
        DateTime updatedAtUtc)
    {
        var trimmedTitle = ValidateAndTrimTitle(title);
        ValidateDescription(description);
        ValidateStatus(status);

        if (!IsAllowedTransition(Status, status))
            throw new TaskStatusTransitionException(Status, status);

        Title = trimmedTitle;
        Description = description;
        Status = status;
        DueDateUtc = dueDateUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    private static bool IsAllowedTransition(TaskItemStatus from, TaskItemStatus to)
    {
        if (from == to)
            return true;

        return (from, to) switch
        {
            (TaskItemStatus.Pending, TaskItemStatus.InProgress) => true,
            (TaskItemStatus.InProgress, TaskItemStatus.Completed) => true,
            (TaskItemStatus.Pending, TaskItemStatus.Completed) => true,
            (TaskItemStatus.Completed, TaskItemStatus.InProgress) => true,
            _ => false
        };
    }

    private static string ValidateAndTrimTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length > TitleMaxLength)
            throw new ArgumentException($"Title must not exceed {TitleMaxLength} characters.", nameof(title));

        return trimmedTitle;
    }

    private static void ValidateDescription(string? description)
    {
        if (description is { Length: > DescriptionMaxLength })
            throw new ArgumentException($"Description must not exceed {DescriptionMaxLength} characters.", nameof(description));
    }

    private static void ValidateStatus(TaskItemStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Status is not a supported value.", nameof(status));
    }
}
