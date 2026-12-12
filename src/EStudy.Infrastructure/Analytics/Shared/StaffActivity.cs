using EStudy.Infrastructure.SelfStudy.Dashboard;

namespace EStudy.Infrastructure.Analytics.Shared;

internal static class StaffActivity
{
    internal static object[] Recent(
        IEnumerable<StudyActivity> activity,
        IReadOnlyDictionary<Guid, string> names
    ) => ProjectActivity(activity, names, 8);

    internal static object[] ProjectActivity(
        IEnumerable<StudyActivity> activity,
        IReadOnlyDictionary<Guid, string> names,
        int limit
    ) =>
        activity
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .Take(limit)
            .Select(row =>
                (object)
                    new
                    {
                        row.Id,
                        name = names.GetValueOrDefault(row.LearnerId),
                        row.Title,
                        row.Module,
                        row.Status,
                        row.UpdatedAt,
                        row.CompletedAt,
                        row.Percent,
                    }
            )
            .ToArray();
}
