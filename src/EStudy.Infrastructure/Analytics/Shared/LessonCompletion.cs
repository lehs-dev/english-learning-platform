namespace EStudy.Infrastructure.Analytics.Shared;

internal sealed record LessonCompletion(
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    DateTimeOffset FirstCompletedAt
);
