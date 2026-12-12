namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record LessonCompletion(
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    DateTimeOffset FirstCompletedAt
);
