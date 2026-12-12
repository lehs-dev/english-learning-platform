namespace EStudy.Application.Analytics;

public sealed record AnalyticsMetricDto(
    long Numerator,
    long Denominator,
    decimal RatePercent
);
