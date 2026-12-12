namespace EStudy.Application.Analytics;

public sealed record TeacherAnalyticsRelease(
    Guid CourseVersionId,
    DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc,
    decimal? CompletionRatePercent,
    decimal? ErrorRatePercent
);
