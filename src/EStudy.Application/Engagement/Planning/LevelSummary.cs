namespace EStudy.Application.Engagement.Planning;

public sealed record LevelSummary(
    Guid LearnerId,
    string DisplayName,
    long TotalXp,
    short LevelNo,
    string Label
);
