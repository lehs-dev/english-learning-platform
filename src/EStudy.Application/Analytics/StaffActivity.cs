namespace EStudy.Application.Analytics;

internal static class StaffActivity
{
    internal static RecentStudyActivity[] Recent(
        IEnumerable<StudyActivity> activity,
        IReadOnlyDictionary<Guid, string?> names,
        int limit = 8
    ) =>
        activity
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .Take(limit)
            .Select(row => new RecentStudyActivity(
                row.Id,
                names.GetValueOrDefault(row.LearnerId),
                row.Title,
                row.Module,
                row.Status,
                row.UpdatedAt,
                row.CompletedAt,
                row.Percent
            ))
            .ToArray();
}
