namespace EStudy.Application.Engagement;

public sealed record StudyDaySummary(
    DateOnly Date,
    string TimeZoneId,
    int GoalMinutes,
    long ActiveSeconds,
    bool GoalReached,
    bool Qualified,
    int StreakDays,
    DateTimeOffset? CheckedInAt = null
);
