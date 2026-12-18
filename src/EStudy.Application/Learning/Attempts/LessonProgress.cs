namespace EStudy.Application.Learning.Attempts;

public sealed record LessonProgress(
    long LessonId,
    string ProgressState,
    DateTime? FirstCompletedAt,
    long? OpenAttemptId,
    decimal? BestScore,
    DateTime LastActivityAt,
    string Module,
    long LastAttemptId
)
{
    public long? EnrollmentId { get; init; }
}
