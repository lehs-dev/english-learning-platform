namespace EStudy.Application.Analytics;

public sealed record AnalyticsMetricsDto(
    AnalyticsMetricDto Completion,
    AnalyticsMetricDto Error
);
