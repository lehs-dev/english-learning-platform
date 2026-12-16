namespace EStudy.Application.Analytics.Teaching;

public sealed record TeacherRosterEntry(
    Guid Id,
    Guid VersionId,
    string CourseTitle,
    Guid LearnerId,
    string? Name,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? LastActivity,
    int Completed,
    int TotalLessons,
    int CompletedLessons,
    DateTimeOffset? CompletedAt,
    decimal? BestQuizPercent
);
