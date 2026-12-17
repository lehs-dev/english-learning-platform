using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public sealed record LessonPreview(
    Lesson Lesson,
    LessonVersion Version,
    IReadOnlyList<LessonPart> Parts
);
