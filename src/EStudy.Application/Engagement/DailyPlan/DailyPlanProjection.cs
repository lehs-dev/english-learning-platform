using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public static class DailyPlanProjection
{
    public static DailyPlanDetail Project(
        DailyPlanState plan,
        IReadOnlyList<PlanTask> tasks
    )
    {
        var seconds = tasks
            .Where(task => task.Status != "Unavailable")
            .Sum(task => task.Target.Seconds!.Value);
        var state =
            seconds == 0 ? "Empty"
            : seconds < plan.GoalMinutes * 60 ? "Partial"
            : "Full";
        var safe = tasks
            .Select(task =>
                task.Status == "Unavailable"
                    ? task with
                    {
                        Target = task.Target with
                        {
                            Title = "Học liệu không khả dụng",
                        },
                    }
                    : task
            )
            .ToArray();
        return new(
            plan.Id,
            plan.Revision,
            plan.Date,
            plan.TimeZoneId,
            plan.GoalMinutes,
            plan.StartUtc,
            plan.EndUtc,
            plan.PlannerVersion,
            plan.DurationVersion,
            state,
            seconds,
            safe,
            plan.Selection.Skipped
        );
    }
}
