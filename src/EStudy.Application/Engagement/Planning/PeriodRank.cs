namespace EStudy.Application.Engagement.Planning;

public sealed record PeriodRank(
    long Rank,
    string DisplayName,
    string? AvatarUrl,
    long PeriodXp,
    long LevelNo,
    bool IsMe
);
