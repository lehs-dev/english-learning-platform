namespace EStudy.Application.Analytics;

// P-11 fixed closed UTC cohorts. Counts are internal projection inputs only.
public sealed record AnalyticsSlice
{
    private AnalyticsSlice(Guid courseVersionId, DateTimeOffset start, DateTimeOffset end)
    {
        CourseVersionId = courseVersionId;
        PeriodStartUtc = start;
        PeriodEndUtc = end;
    }

    public Guid CourseVersionId { get; }
    public DateTimeOffset PeriodStartUtc { get; }
    public DateTimeOffset PeriodEndUtc { get; }

    public static AnalyticsSlice? TryCreate(Guid versionId, int year, int month, DateTimeOffset now)
    {
        if (versionId == Guid.Empty || year is < 1 or > 9998 || month is < 1 or > 12)
            return null;
        var start = new DateTimeOffset(year, month, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(1);
        var utc = now.ToUniversalTime();
        var currentMonth = new DateTimeOffset(utc.Year, utc.Month, 1, 0, 0, 0, TimeSpan.Zero);
        if (end > currentMonth || (currentMonth - start).TotalDays > 366)
            return null;
        return new AnalyticsSlice(versionId, start, end);
    }
}

// Internal query-port facts, not an HTTP DTO. One row per fixed slice.
// Distinct contributors must be measured separately for each denominator.
public sealed record AnalyticsCounts(long StartedSessions, long CompletedSessions,
    long CompletionLearners, long GradedOutcomes, long IncorrectOutcomes, long ErrorLearners);

public sealed record AnalyticsMetricDto(long Numerator, long Denominator, decimal RatePercent);
public sealed record AnalyticsMetricsDto(AnalyticsMetricDto Completion, AnalyticsMetricDto Error);
public sealed record AnalyticsDto(Guid CourseVersionId, DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc, AnalyticsMetricsDto? Metrics);

public static class AnalyticsContract
{
    // Approved P-11 threshold; both denominators must independently qualify.
    public const int ProposedMinimumCohort = 5;

    public static AnalyticsDto Project(AnalyticsSlice slice, AnalyticsCounts? sealedCounts)
    {
        AnalyticsMetricsDto? metrics = null;
        if (sealedCounts is { } counts)
        {
            if (counts.StartedSessions < 0 || counts.CompletedSessions < 0 ||
                counts.CompletedSessions > counts.StartedSessions ||
                counts.CompletionLearners < 0 || counts.CompletionLearners > counts.StartedSessions ||
                counts.GradedOutcomes < 0 || counts.IncorrectOutcomes < 0 ||
                counts.IncorrectOutcomes > counts.GradedOutcomes ||
                counts.ErrorLearners < 0 || counts.ErrorLearners > counts.GradedOutcomes ||
                counts.ErrorLearners > counts.CompletionLearners ||
                counts.ErrorLearners > counts.CompletedSessions)
                throw new ArgumentException("Invalid aggregate counts.", nameof(sealedCounts));

            if (counts.CompletionLearners >= ProposedMinimumCohort &&
                counts.ErrorLearners >= ProposedMinimumCohort)
                metrics = new AnalyticsMetricsDto(
                    Metric(counts.CompletedSessions, counts.StartedSessions),
                    Metric(counts.IncorrectOutcomes, counts.GradedOutcomes));
        }
        return new AnalyticsDto(slice.CourseVersionId, slice.PeriodStartUtc, slice.PeriodEndUtc, metrics);
    }

    private static AnalyticsMetricDto Metric(long numerator, long denominator) =>
        new(numerator, denominator, Math.Round(100m * numerator / denominator, 2,
            MidpointRounding.AwayFromZero));
}
