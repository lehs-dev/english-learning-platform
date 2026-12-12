namespace EStudy.Application.Content;

public sealed record TeacherCourseScopeTarget(
    Guid VersionId,
    Guid CourseId,
    Guid AuthorId
);
