using EStudy.Application.Identity;

namespace EStudy.Application.Analytics.Teaching;

public sealed class TeacherDashboardService(
    ITeacherDashboardReader reader,
    TimeProvider clock
)
{
    public async Task<TeacherDashboard> ReadAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        var roster = await reader.RosterAsync(actor.Id, ct);
        var since = clock.GetUtcNow().AddDays(-30);
        var learners = roster
            .DistinctBy(row => row.LearnerId)
            .ToDictionary(row => row.LearnerId, row => row.Name);
        var learnerIds = learners.Keys.ToArray();
        var levels = await reader.LevelsAsync(learnerIds, ct);
        var recent = await reader.RecentAsync(actor.Id, since, ct);
        var counts = await reader.CourseCountsAsync(actor.Id, ct);
        return new TeacherDashboard(
            Roster: roster,
            LearnerCount: learners.Count,
            EnrollmentCount: roster.Length,
            CompletedCourseEnrollments: roster.Count(row =>
                row.CompletedAt.HasValue
            ),
            EnrollmentStatuses: roster
                .CountBy(row => row.Status)
                .Select(group => new StatusCount(group.Key, group.Value)),
            Levels: levels,
            ScoredSessions: recent.Count(row => row.Percent.HasValue),
            AverageScore: recent.Average(row => row.Percent),
            RecentActivity: StaffActivity.Recent(recent, learners),
            CanCreateCourses: actor.Has(Permissions.Create),
            CourseCount: counts.Total,
            PublishedCourseCount: counts.Published
        );
    }
}
