using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record DailyPlanState(
    Guid Id,
    Guid LearnerId,
    Guid StudyDayId,
    DateOnly Date,
    string TimeZoneId,
    int GoalMinutes,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string PlannerVersion,
    string DurationVersion,
    Guid Revision,
    PlanSelection Selection
)
{
    public static DailyPlanState Create(Guid learnerId, StudyDay day) =>
        new(
            Guid.NewGuid(),
            learnerId,
            day.Id,
            day.Date,
            day.TimeZoneId,
            day.GoalMinutes,
            day.StartUtc,
            day.EndUtc,
            DailyPlanner.Version,
            PlanDurationV1.Version,
            Guid.Empty,
            new([], [])
        );

    public DailyPlanState Replace(PlanSelection selection) =>
        this with
        {
            Selection = selection,
            Revision = Guid.NewGuid(),
        };
}
