namespace EStudy.Application.Analytics;

public sealed record AdminAnalyticsResult(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    long NewEnrollments,
    long SessionStarts
);
