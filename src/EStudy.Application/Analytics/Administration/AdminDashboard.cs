namespace EStudy.Application.Analytics.Administration;

public sealed record AdminDashboard(
    IReadOnlyList<AdminAccountRow> Accounts,
    IReadOnlyList<TeacherApplicationRow> Applications,
    bool CanManageAccounts,
    bool CanManageDemoAdminStatus,
    int Courses,
    int Published,
    int Pending,
    IEnumerable<AccountKindCount> AccountKinds,
    StatusCount[] CourseStatuses,
    IEnumerable<StatusCount> ApplicationStatuses,
    int Enrollments,
    int StudySessions,
    int CourseSessions,
    IEnumerable<ModuleUsage> ModuleUsage,
    RecentStudyActivity[] RecentActivity,
    RecentStudyActivity[] Results,
    string Announcement
);
