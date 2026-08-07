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
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length > TitleMaxLength)
            throw new ArgumentException($"Title must not exceed {TitleMaxLength} characters.", nameof(title));

        if (description is { Length: > DescriptionMaxLength })
            throw new ArgumentException($"Description must not exceed {DescriptionMaxLength} characters.", nameof(description));

        if (!Enum.IsDefined(status))
            throw new ArgumentException("Status is not a supported value.", nameof(status));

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
}
