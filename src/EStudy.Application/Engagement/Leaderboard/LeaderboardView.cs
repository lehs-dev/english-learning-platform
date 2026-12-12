namespace EStudy.Application.Engagement;

public sealed record LeaderboardView(
    Guid AccountId,
    string Period,
    DateTimeOffset? StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    int Page,
    IReadOnlyList<RankedLearner> Items,
    RankedLearner? You,
    bool HasMore
);
