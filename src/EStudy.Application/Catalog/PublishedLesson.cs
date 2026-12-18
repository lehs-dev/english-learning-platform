namespace EStudy.Application.Catalog;

public sealed record PublishedLesson(
    long LessonId,
    long VersionId,
    string Module,
    string Title,
    byte Cefr,
    short Minutes
);
