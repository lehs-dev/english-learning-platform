using EStudy.Application.Common;
using EStudy.Application.Identity.Accounts;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public static class GovernanceMutationPolicy
{
    public static string[] ValidatePermissions(
        CurrentGovernanceActor actor,
        IReadOnlyList<string> permissions
    )
    {
        if (
            permissions is null
            || permissions.Count > Permissions.Catalogue.Count
            || permissions.Any(code => !Permissions.IsCatalogueMember(code))
            || permissions.Distinct(StringComparer.Ordinal).Count()
                != permissions.Count
        )
            throw new UseCaseException(
                400,
                "identity.invalid_permissions",
                "Use distinct exact catalogue codes."
            );
        if (
            permissions.Any(code =>
                !Permissions.IsGovernedDelegationEnabled(code)
            )
            || !AccountAuthorizationPolicy.CanDelegate(
                actor.Grants,
                permissions
            )
        )
            throw AccountGovernanceAuthority.Denied();
        return permissions
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
    }

    public static string ValidateName(
        string name,
        string? normalized,
        string? learnerName,
        string? teacherName
    )
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (
            trimmed.Length is < 1 or > 256
            || string.IsNullOrWhiteSpace(normalized)
            || normalized.Length > 256
        )
            throw new UseCaseException(
                400,
                "identity.invalid_role_name",
                "Provide a valid role name."
            );
        if (normalized == learnerName || normalized == teacherName)
            throw AccountGovernanceAuthority.Denied();
        return normalized;
    }

    public static void RequireEditableRole(
        GovernanceRoleSnapshot role,
        string revision,
        string? learnerName,
        string? teacherName
    )
    {
        if (
            role.NormalizedName == learnerName
            || role.NormalizedName == teacherName
        )
            throw AccountGovernanceAuthority.Denied();
        if (role.IsArchived)
            throw GovernanceMutationErrors.Conflict(
                "identity.role_archived",
                "Archived role cannot be modified or assigned."
            );
        if (
            string.IsNullOrEmpty(revision)
            || !string.Equals(role.Revision, revision, StringComparison.Ordinal)
        )
            throw GovernanceMutationErrors.Conflict(
                "identity.stale_role_revision",
                "Refresh the role and retry."
            );
    }

    public static void RequireEditableClaims(
        CurrentGovernanceActor actor,
        GovernanceRoleClaims claims
    )
    {
        if (
            claims.Legacy.Any(claim =>
                claim.Type != "permission"
                || !Permissions.IsRuntimeSupported(claim.Value)
            )
            || claims.Governed.Any(code =>
                !Permissions.IsGovernedDelegationEnabled(code)
            )
            || !AccountAuthorizationPolicy.CanDelegate(
                actor.Grants,
                claims
                    .Legacy.Select(claim => claim.Value!)
                    .Concat(claims.Governed)
            )
        )
            throw AccountGovernanceAuthority.Denied();
    }

    public static void RequireMembershipTarget(
        CurrentGovernanceActor actor,
        AccountAccessSnapshot state,
        IReadOnlySet<string> targetGrants,
        bool assign
    )
    {
        if (
            state.AccountKind != "Admin"
            && !targetGrants.Contains(Permissions.AdminAccess)
            && !(
                state.AccountKind == "Learner"
                && actor.Scopes.Contains(UserManagementScope.AllLearners)
            )
            && !(
                state.AccountKind == "Teacher"
                && actor.Scopes.Contains(UserManagementScope.AllTeachers)
            )
        )
            throw GovernanceMutationErrors.Missing();
        if (assign && (state.IsSuspended || state.ActivationState != "Active"))
            throw AccountGovernanceAuthority.Denied();
    }

    public static void RequireCurrentEpoch(
        long currentEpoch,
        long expectedEpoch
    )
    {
        if (currentEpoch != expectedEpoch)
            throw GovernanceMutationErrors.Conflict(
                "identity.stale_epoch",
                "Refresh the target account and retry."
            );
    }

    public static void RequireMembershipChange(bool member, bool assign)
    {
        if (assign == member)
            throw GovernanceMutationErrors.Conflict(
                "identity.membership_conflict",
                "Membership already has the requested state."
            );
    }
}
