namespace EStudy.Application.Content;

public sealed record TeacherCourseScopeView(
    Guid TeacherId,
    Guid CourseId,
    Guid AnchorVersionId,
    Guid Revision,
    bool Authoring,
    bool Guidance,
    bool Analytics,
    DateTimeOffset ChangedAt
);
