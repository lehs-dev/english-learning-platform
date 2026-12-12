using EStudy.Application.Common;

namespace EStudy.Application.Identity.AccountAdministration.Queries;

public static class AccountGovernanceReadPolicy
{
    public const int PageSize = 30;

    public static void ValidatePage(int page)
    {
        if (page < 1 || page > int.MaxValue / PageSize)
            throw new UseCaseException(
                400,
                "identity.invalid_page",
                "Invalid page."
            );
    }

    public static void RequireAccountReader(CurrentGovernanceActor actor)
    {
        if (
            !actor.Grants.Contains(Permissions.SuspendUsers)
            && !actor.Grants.Contains(Permissions.ReinstateUsers)
            && !(
                actor.StructuralSuperAdmin
                && actor.Grants.Contains(Permissions.AssignRoles)
            )
        )
            throw AccountGovernanceAuthority.Denied();
    }

    public static GovernanceRoleView RoleView(
        CurrentGovernanceActor actor,
        GovernanceRoleReadItem item
    )
    {
        var role = item.Role;
        var raw = item.Claims.Legacy;
        var explicitGrants = item.Claims.Governed;
        var codes = raw.Where(claim =>
                claim.Type == "permission"
                && Permissions.IsRuntimeSupported(claim.Value)
            )
            .Select(claim => claim.Value!)
            .Concat(explicitGrants)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
        var editable =
            actor.StructuralSuperAdmin
            && !role.IsArchived
            && !item.AssignedToActor
            && role.NormalizedName != "LEARNER"
            && role.NormalizedName != "TEACHERAUTHORING"
            && explicitGrants.All(Permissions.IsGovernedDelegationEnabled)
            && raw.All(claim =>
                claim.Type == "permission"
                && Permissions.IsRuntimeSupported(claim.Value)
            )
            && AccountAuthorizationPolicy.CanDelegate(actor.Grants, codes);
        return new(
            role.Id,
            role.Name ?? "",
            role.Revision ?? "",
            role.IsArchived,
            editable,
            codes
        );
    }

    public static string[] Grantable(CurrentGovernanceActor actor) =>
        actor.StructuralSuperAdmin
            ? Permissions
                .Catalogue.Where(code =>
                    Permissions.IsGovernedDelegationEnabled(code)
                    && AccountAuthorizationPolicy.CanDelegate(
                        actor.Grants,
                        [code]
                    )
                )
                .ToArray()
            : [];
}
