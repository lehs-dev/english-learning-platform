using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Queries;

internal static class AccountGovernanceQueryScope
{
    internal static IQueryable<AccountState> Apply(
        StudyDbContext db,
        AccountGovernanceReadScope scope
    )
    {
        // Apply exact active-role administrator membership before pagination.
        var administrators =
            from membership in db.UserRoles
            join claim in db.RoleClaims on membership.RoleId equals claim.RoleId
            where
                EF.Functions.Collate(
                    claim.ClaimType!,
                    "Latin1_General_100_BIN2"
                ) == "permission"
                && EF.Functions.Collate(
                    claim.ClaimValue!,
                    "Latin1_General_100_BIN2"
                ) == Permissions.AdminAccess
                && !db.Set<RoleGovernanceState>()
                    .Any(state =>
                        state.RoleId == membership.RoleId
                        && state.ArchivedAt != null
                    )
            select membership.UserId;
        return db
            .AccountStates.AsNoTracking()
            .Where(account =>
                scope.IncludeAdministrators
                    && (
                        account.AccountKind == "Admin"
                        || administrators.Contains(account.UserId)
                    )
                || account.AccountKind != "Admin"
                    && !administrators.Contains(account.UserId)
                    && (
                        scope.IncludeLearners
                            && account.AccountKind == "Learner"
                        || scope.IncludeTeachers
                            && account.AccountKind == "Teacher"
                    )
            );
    }
}
