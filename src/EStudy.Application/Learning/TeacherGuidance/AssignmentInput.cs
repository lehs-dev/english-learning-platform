namespace EStudy.Application.Learning;

public sealed record AssignmentInput(
    Guid ExpectedAccountId,
    Guid ExpectedRelationshipRevision,
    Guid RequestId,
    Guid LessonId,
    string? Instructions,
    DateTimeOffset? DueAt,
    bool RequirePass = false,
    Guid? PreviousAssignmentId = null,
    Guid? ExpectedPreviousRevision = null
);
