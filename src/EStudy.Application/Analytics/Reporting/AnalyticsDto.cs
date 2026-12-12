namespace EStudy.Application.Analytics;

public sealed record AnalyticsDto(
    Guid CourseVersionId,
    DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc,
    AnalyticsMetricsDto? Metrics
);
