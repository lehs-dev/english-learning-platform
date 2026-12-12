namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record QaCourse(
    Guid CourseId,
    Guid SourceId,
    Guid AuthorId,
    string[] Tags
);
