namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record QaCourse(
    Guid CourseId,
    Guid SourceId,
    Guid AuthorId,
    string[] Tags
);
