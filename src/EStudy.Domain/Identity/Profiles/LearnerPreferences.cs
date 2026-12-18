namespace EStudy.Domain.Identity.Profiles;

public sealed record LearnerPreferences(
    byte? CurrentLevel,
    byte? TargetLevel,
    short MinutesPerDay,
    string TimeZoneId = "Asia/Ho_Chi_Minh",
    string Accent = "US",
    string? Goal = null,
    bool InRanking = false,
    bool AllowFriendRequests = true
);
