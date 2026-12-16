using System.Text.Json;
using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

internal static class DailyPlanStorage
{
    internal static string Encode(PlanSelection selection) =>
        JsonSerializer.Serialize(selection);

    internal static DailyPlanState Read(DailyPlanRow row) =>
        new(
            row.Id,
            row.LearnerId,
            row.StudyDayId,
            row.Date,
            row.TimeZoneId,
            row.GoalMinutes,
            row.StartUtc,
            row.EndUtc,
            row.PlannerVersion,
            row.DurationVersion,
            row.Revision,
            JsonSerializer.Deserialize<PlanSelection>(row.StateJson)
                ?? throw new InvalidOperationException("Invalid stored plan.")
        );
}
