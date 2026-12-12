namespace EStudy.Application.Engagement;

public sealed record LeaderboardSlice(
    IReadOnlyList<RankedLearner> Items,
    RankedLearner? You,
    bool HasMore
);
