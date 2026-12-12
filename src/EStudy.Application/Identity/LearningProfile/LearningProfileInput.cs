namespace EStudy.Application.Identity;

public sealed record LearningProfileInput(
    Guid ExpectedAccountId,
    string? Level,
    string? Goal,
    string? Accent,
    int DailyMinutes,
    string? TimeZoneId,
    string? LeaderboardDisplayMode,
    string? LeaderboardDisplayName,
    Guid? Revision
);
