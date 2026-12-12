using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public static class AccountAuthorizationPolicy
{
    public static IReadOnlyList<string> ProtectedCapabilities { get; } =
        Array.AsReadOnly(
            new[]
            {
                Permissions.AdminAccess,
                Permissions.ManageRoles,
                Permissions.AssignRoles,
                Permissions.SuspendUsers,
                Permissions.ReinstateUsers,
                Permissions.ConfigureSystem,
                Permissions.ReadAudit,
            }
        );

    // Explicit initial delegation policy. Runtime activation is independently required;
    // no protected capability is assignable through ordinary role mutations.
    private static readonly HashSet<string> Grantable = new(
        StringComparer.Ordinal
    )
    {
        Permissions.Create,
        Permissions.Review,
        Permissions.Approve,
        Permissions.Publish,
        Permissions.Unpublish,
        Permissions.TeacherApplicationReview,
        Permissions.TeacherApplicationApprove,
        Permissions.AssignTeachers,
        Permissions.ReturnContent,
        Permissions.ConfigureScoring,
        Permissions.ReverseXp,
        Permissions.ExcludeLeaderboard,
        Permissions.ReinstateLeaderboard,
        Permissions.ReadAnalytics,
        Permissions.ReadTeacherAnalytics,
        Permissions.ReadReports,
        Permissions.AssignReports,
        Permissions.InvestigateReports,
        Permissions.ResolveReports,
        Permissions.DismissReports,
        Permissions.TeacherActivationReissue,
        Permissions.TeacherProfileReview,
    };

    public static bool HasExactGrant(
        IEnumerable<string> grants,
        string permission
    ) => grants.Contains(permission, StringComparer.Ordinal);

    public static bool HasSuperAdminCapabilities(IEnumerable<string> grants) =>
        ProtectedCapabilities.All(code => HasExactGrant(grants, code));

    public static bool IsStructuralSuperAdmin(
        IEnumerable<string> grants,
        bool active,
        bool suspended,
        bool credentialEligible
    ) =>
        active
        && !suspended
        && credentialEligible
        && HasSuperAdminCapabilities(grants);

    public static bool CanDelegate(
        IEnumerable<string> actorGrants,
        IEnumerable<string> roleGrants
    ) =>
        roleGrants.All(code =>
            Permissions.IsCatalogueMember(code)
            && Grantable.Contains(code)
            && HasExactGrant(actorGrants, code)
        );

    public static bool CanManageAccount(
        IEnumerable<string> actorGrants,
        bool actorStructuralSuperAdmin,
        IReadOnlySet<UserManagementScope> scopes,
        IEnumerable<string> targetGrants,
        string targetKind,
        bool suspend,
        bool self
    )
    {
        if (
            self
            || !HasExactGrant(actorGrants, Permissions.AdminAccess)
            || !HasExactGrant(
                actorGrants,
                suspend ? Permissions.SuspendUsers : Permissions.ReinstateUsers
            )
        )
            return false;
        // Admin capability wins over the underlying account kind.
        if (
            targetKind == "Admin"
            || HasExactGrant(targetGrants, Permissions.AdminAccess)
        )
            return actorStructuralSuperAdmin
                && HasSuperAdminCapabilities(actorGrants);
        return targetKind switch
        {
            "Learner" => scopes.Contains(UserManagementScope.AllLearners),
            "Teacher" => scopes.Contains(UserManagementScope.AllTeachers),
            _ => false,
        };
    }

    public static void RequireLastStructuralSuperAdmin(int eligibleCount)
    {
        if (eligibleCount < 1)
            throw new UseCaseException(
                409,
                "identity.last_super_admin",
                "At least one eligible Super Admin is required."
            );
    }
}
