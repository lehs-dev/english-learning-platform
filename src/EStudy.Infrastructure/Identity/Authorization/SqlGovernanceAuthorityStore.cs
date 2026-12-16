using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlGovernanceAuthorityStore(StudyDbContext db)
    : IGovernanceAuthorityStore
{
    public void RequireTransaction()
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Governance authority must be read inside the shared transaction."
            );
    }

    public async Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == userId, ct);
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == userId, ct);
        var governance = await db.Set<AccountGovernanceState>()
            .AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == userId, ct);
        return user is null || state is null
            ? null
            : Map(user, state, governance);
    }

    public async Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct);

    public async Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct)
    {
        // The query limits candidates; Application evaluates their exact grants
        // and credential eligibility. Temporary lockout is not structural.
        var adminIds =
            from membership in db.UserRoles.AsNoTracking()
            join claim in db.RoleClaims.AsNoTracking()
                on membership.RoleId equals claim.RoleId
            where
                claim.ClaimType == "permission"
                && claim.ClaimValue == Permissions.AdminAccess
            select membership.UserId;
        var candidates = await (
            from user in db.Users.AsNoTracking()
            join state in db.AccountStates.AsNoTracking()
                on user.Id equals state.UserId
            where
                state.ActivationState == "Active"
                && !state.IsSuspended
                && adminIds.Contains(user.Id)
            select new { User = user, State = state }
        ).ToListAsync(ct);
        return candidates
            .Select(candidate => Map(candidate.User, candidate.State, null))
            .ToArray();
    }

    private static GovernanceAuthorityAccount Map(
        IdentityUser<Guid> user,
        AccountState state,
        AccountGovernanceState? governance
    )
    {
        var scopes = new HashSet<UserManagementScope>();
        if (governance?.AllLearners == true)
            scopes.Add(UserManagementScope.AllLearners);
        if (governance?.AllTeachers == true)
            scopes.Add(UserManagementScope.AllTeachers);
        return new(
            user.Id,
            !string.IsNullOrWhiteSpace(user.UserName)
                && !string.IsNullOrWhiteSpace(user.PasswordHash)
                && !string.IsNullOrWhiteSpace(user.SecurityStamp),
            user.SecurityStamp,
            user.EmailConfirmed,
            state.AccountKind,
            state.ActivationState,
            state.ActivatedAt,
            state.IsSuspended,
            user.LockoutEnabled,
            user.LockoutEnd,
            governance?.AuthorizationEpoch ?? 0,
            scopes
        );
    }
}
