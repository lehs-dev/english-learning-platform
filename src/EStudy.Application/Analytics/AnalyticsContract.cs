namespace EStudy.Application.Analytics;

public static class AnalyticsContract
{
    // Approved P-11 threshold; both denominators must independently qualify.
    public const int ProposedMinimumCohort = 5;

    public static AnalyticsDto Project(
        AnalyticsSlice slice,
        AnalyticsCounts? sealedCounts
    )
    {
        AnalyticsMetricsDto? metrics = null;
        if (sealedCounts is { } counts)
        {
            if (
                counts.StartedSessions < 0
                || counts.CompletedSessions < 0
                || counts.CompletedSessions > counts.StartedSessions
                || counts.CompletionLearners < 0
                || counts.CompletionLearners > counts.StartedSessions
                || counts.GradedOutcomes < 0
                || counts.IncorrectOutcomes < 0
                || counts.IncorrectOutcomes > counts.GradedOutcomes
                || counts.ErrorLearners < 0
                || counts.ErrorLearners > counts.GradedOutcomes
                || counts.ErrorLearners > counts.CompletionLearners
                || counts.ErrorLearners > counts.CompletedSessions
            )
                throw new ArgumentException(
                    "Invalid aggregate counts.",
                    nameof(sealedCounts)
                );

            if (
                counts.CompletionLearners >= ProposedMinimumCohort
                && counts.ErrorLearners >= ProposedMinimumCohort
            )
                metrics = new AnalyticsMetricsDto(
                    Metric(counts.CompletedSessions, counts.StartedSessions),
                    Metric(counts.IncorrectOutcomes, counts.GradedOutcomes)
                );
        }
        return new AnalyticsDto(
            slice.CourseVersionId,
            slice.PeriodStartUtc,
            slice.PeriodEndUtc,
            metrics
        );
    }

    private static AnalyticsMetricDto Metric(
        long numerator,
        long denominator
    ) =>
        new(
            numerator,
            denominator,
            Math.Round(
                100m * numerator / denominator,
                2,
                MidpointRounding.AwayFromZero
            )
        );
}
