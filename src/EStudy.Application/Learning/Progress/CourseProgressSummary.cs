namespace EStudy.Application.Learning;

public sealed record CourseProgressSummary(
    int TotalLessons,
    int CompletedLessons,
    int PassedLessons,
    DateTimeOffset? FirstCompletedAt
);
