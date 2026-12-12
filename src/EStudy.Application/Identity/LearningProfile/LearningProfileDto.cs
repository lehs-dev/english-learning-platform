namespace EStudy.Application.Identity;

public sealed record LearningProfileDto(
    string Level,
    string Goal,
    string? Accent,
    int DailyMinutes,
    string TimeZoneId,
    string LeaderboardDisplayMode,
    string? LeaderboardDisplayName,
    Guid Revision,
    DateTimeOffset UpdatedAt
);
