using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record DailyPlanDetail(
    Guid Id,
    Guid Revision,
    DateOnly Date,
    string TimeZoneId,
    int GoalMinutes,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string PlannerVersion,
    string DurationVersion,
    string State,
    int EstimatedSeconds,
    IReadOnlyList<PlanTask> Tasks,
    IReadOnlyList<PlanSkip> Skipped
);
