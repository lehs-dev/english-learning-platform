namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record CourseCompletion(
    Guid EnrollmentId,
    Guid LessonId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt
);
