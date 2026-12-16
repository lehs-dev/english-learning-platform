namespace EStudy.Application.SelfStudy;

public sealed record CourseCompletionFact(
    Guid EnrollmentId,
    Guid LessonId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt
);
