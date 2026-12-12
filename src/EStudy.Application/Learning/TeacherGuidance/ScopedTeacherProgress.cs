namespace EStudy.Application.Learning;

public sealed record ScopedTeacherProgress(
    Guid RelationshipId,
    string Alias,
    string CourseTitle,
    GuidedPage<ScopedLessonProgress> Lessons
);
