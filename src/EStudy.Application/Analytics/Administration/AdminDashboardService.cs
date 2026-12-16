using EStudy.Application.Identity;
using EStudy.Application.Site;

namespace EStudy.Application.Analytics.Administration;

public sealed class AdminDashboardService(
    IAdminDashboardReader reader,
    ISiteQueries site,
    TimeProvider clock
)
{
    public async Task<AdminDashboard> ReadAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        var now = clock.GetUtcNow();
        var accounts = await reader.AccountsAsync(now, ct);
        var applications = await reader.ApplicationsAsync(ct);
        var recent = await reader.ActivityAsync(now.AddDays(-30), ct);
        var names = accounts.ToDictionary(row => row.Id, row => row.Name);
        var courseStates = await reader.CourseStatusesAsync(ct);
        var canManage = actor.Has(Permissions.AssignRoles);
        var canManageDemoAdmin =
            canManage && !await reader.GovernanceInitializedAsync(ct);
        var counts = await reader.CountsAsync(ct);
        var coursesByStatus = courseStates
            .CountBy(status => status)
            .ToDictionary();
        return new AdminDashboard(
            Accounts: accounts,
            Applications: applications,
            CanManageAccounts: canManage,
            CanManageDemoAdminStatus: canManageDemoAdmin,
            Courses: courseStates.Length,
            Published: coursesByStatus.GetValueOrDefault("Published"),
            Pending: coursesByStatus.GetValueOrDefault("InReview"),
            AccountKinds: accounts
                .CountBy(row => row.Kind)
                .Select(group => new AccountKindCount(group.Key, group.Value)),
            CourseStatuses: coursesByStatus
                .Select(row => new StatusCount(row.Key, row.Value))
                .ToArray(),
            ApplicationStatuses: applications
                .CountBy(row => row.Status)
                .Select(group => new StatusCount(group.Key, group.Value)),
            Enrollments: counts.Enrollments,
            StudySessions: counts.SelfStudy,
            CourseSessions: counts.Courses,
            ModuleUsage: recent
                .CountBy(row => row.Module)
                .Select(group => new ModuleUsage(group.Key, group.Value)),
            RecentActivity: StaffActivity.Recent(recent, names),
            Results: StaffActivity.Recent(
                recent.Where(row => row.CompletedAt.HasValue),
                names,
                150
            ),
            Announcement: await site.AnnouncementAsync(ct)
        );
    }
}
