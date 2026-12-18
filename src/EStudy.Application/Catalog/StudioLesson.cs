using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public sealed record StudioLesson(
    Lesson Lesson,
    LessonVersion? Draft,
    LessonVersion? Live
);
