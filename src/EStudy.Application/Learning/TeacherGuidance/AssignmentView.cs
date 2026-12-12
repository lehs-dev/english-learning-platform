namespace EStudy.Application.Learning;

public sealed record AssignmentView(
    Guid Id,
    Guid RelationshipId,
    Guid LessonId,
    string LessonTitle,
    string Instructions,
    DateTimeOffset AssignedAt,
    DateTimeOffset? DueAt,
    bool RequirePass,
    Guid Revision,
    Guid? PreviousAssignmentId,
    string Status,
    DateTimeOffset? CompletedAt,
    Guid? CompletionSessionId,
    DateTimeOffset? CancelledAt,
    string? CancelReason,
    string? Feedback,
    DateTimeOffset? FeedbackAt,
    bool Available
);
