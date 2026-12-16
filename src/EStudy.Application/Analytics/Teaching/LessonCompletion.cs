namespace EStudy.Application.Analytics.Teaching;

public sealed record LessonCompletion(
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    DateTimeOffset FirstCompletedAt
)
{
    // Both reports use the last of the first completions, so a retry cannot move graduation.
    public static DateTimeOffset? CourseCompletedAt(
        IEnumerable<LessonCompletion> lessons,
        int requiredLessons
    ) =>
        requiredLessons > 0 && lessons.Count() >= requiredLessons
            ? lessons.Max(lesson => lesson.FirstCompletedAt)
            : null;
}
