namespace EStudy.Application.Analytics;

// Internal query-port facts, not an HTTP DTO. One row per fixed slice.
// Distinct contributors must be measured separately for each denominator.
public sealed record AnalyticsCounts(
    long StartedSessions,
    long CompletedSessions,
    long CompletionLearners,
    long GradedOutcomes,
    long IncorrectOutcomes,
    long ErrorLearners
);
