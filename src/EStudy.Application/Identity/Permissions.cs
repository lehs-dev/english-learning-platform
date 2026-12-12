namespace EStudy.Application.Identity;

public static class Permissions
{
    public const string AdminAccess = "admin.access";
    public const string Create = "content.create";
    public const string Review = "content.review";
    public const string Approve = "content.approve";
    public const string Publish = "content.publish";
    public const string Unpublish = "content.unpublish";

    // Development read-only review grant; never seeded or used for a decision.
    public const string TeacherApplicationReview =
        "teachers.applications.review";
    public const string ManageRoles = "roles.manage";
    public const string AssignRoles = "roles.assign";
    public const string SuspendUsers = "users.suspend";
    public const string ReinstateUsers = "users.reinstate";
    public const string ReadAudit = "audit.read";
    public const string TeacherApplicationApprove =
        "teachers.applications.approve";
    public const string AssignTeachers = "teachers.assign";
    public const string ReturnContent = "content.return";
    public const string ConfigureScoring = "content.scoring.configure";
    public const string ReverseXp = "engagement.xp.reverse";
    public const string ExcludeLeaderboard = "engagement.leaderboard.exclude";
    public const string ReinstateLeaderboard =
        "engagement.leaderboard.reinstate";
    public const string ReadAnalytics = "analytics.read";
    public const string ReadTeacherAnalytics = "teachers.analytics.read";
    public const string ReadReports = "reports.read";
    public const string AssignReports = "reports.assign";
    public const string InvestigateReports = "reports.investigate";
    public const string ResolveReports = "reports.resolve";
    public const string DismissReports = "reports.dismiss";
    public const string ConfigureSystem = "system.configure";
    public const string TeacherActivationReissue =
        "teachers.activation.reissue";
    public const string TeacherProfileReview = "teachers.profiles.review";
    public const string ManageOwnTeacherProfile =
        "teachers.profiles.manage-own";
    public const string ManageOwnTeacherOffering =
        "teachers.offerings.manage-own";
    public const string ManageOwnTeacherRelationships =
        "teachers.relationships.manage-own";
    public const string ReadScopedTeacherProgress =
        "teachers.progress.read-scoped";
    public const string ManageScopedTeacherAssignments =
        "teachers.assignments.manage-scoped";

    // Legacy runtime allowlist: expanding the catalogue must never activate dormant claims.
    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                AdminAccess,
                Create,
                Review,
                Approve,
                Publish,
                Unpublish,
                ManageRoles,
                AssignRoles,
                TeacherApplicationReview,
            }
        );

    // Catalogue membership is metadata, not an effective grant or delegation authority.
    // New codes remain unavailable to runtime until their transactional policy is enabled.
    public static IReadOnlyList<string> Catalogue { get; } =
        Array.AsReadOnly(
            All.Concat(
                    new[]
                    {
                        SuspendUsers,
                        ReinstateUsers,
                        ReadAudit,
                        TeacherApplicationApprove,
                        AssignTeachers,
                        ReturnContent,
                        ConfigureScoring,
                        ReverseXp,
                        ExcludeLeaderboard,
                        ReinstateLeaderboard,
                        ReadAnalytics,
                        ReadTeacherAnalytics,
                        ReadReports,
                        AssignReports,
                        InvestigateReports,
                        ResolveReports,
                        DismissReports,
                        ConfigureSystem,
                        TeacherActivationReissue,
                        TeacherProfileReview,
                        ManageOwnTeacherProfile,
                        ManageOwnTeacherOffering,
                        ManageOwnTeacherRelationships,
                        ReadScopedTeacherProgress,
                        ManageScopedTeacherAssignments,
                    }
                )
                .ToArray()
        );

    // Only these non-legacy actions have a wired, scoped governed runtime.
    // This list does not itself confer any grant or activate dormant claims.
    public static bool IsGovernedDelegationEnabled(string? code) =>
        IsRuntimeSupported(code)
        || code
            is ReturnContent
                or ReverseXp
                or ExcludeLeaderboard
                or ReinstateLeaderboard
                or TeacherApplicationApprove
                or TeacherActivationReissue
                or TeacherProfileReview
                or ReadReports
                or AssignReports
                or InvestigateReports
                or ResolveReports
                or DismissReports
                or ReadTeacherAnalytics
                or ReadAnalytics
                or ConfigureScoring;

    public static bool IsRuntimeSupported(string? code) =>
        code is not null && All.Contains(code, StringComparer.Ordinal);

    public static bool IsCatalogueMember(string? code) =>
        code is not null && Catalogue.Contains(code, StringComparer.Ordinal);
}
