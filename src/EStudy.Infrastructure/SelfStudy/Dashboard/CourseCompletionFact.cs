namespace EStudy.Infrastructure.SelfStudy.Dashboard;

internal sealed record CourseCompletionFact(
    Guid EnrollmentId,
    Guid LessonId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt
);
