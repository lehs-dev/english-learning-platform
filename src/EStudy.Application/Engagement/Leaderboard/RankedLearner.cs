namespace EStudy.Application.Engagement;

public sealed record RankedLearner(
    long Rank,
    string DisplayName,
    long Xp,
    bool IsYou
);
