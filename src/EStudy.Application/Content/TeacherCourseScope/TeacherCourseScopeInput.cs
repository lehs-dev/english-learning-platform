namespace EStudy.Application.Content;

public sealed record TeacherCourseScopeInput(
    Guid ExpectedAccountId,
    Guid TeacherId,
    Guid AnchorVersionId,
    Guid? ExpectedRevision,
    bool Authoring,
    bool Guidance,
    bool Analytics,
    string? Reason
);
