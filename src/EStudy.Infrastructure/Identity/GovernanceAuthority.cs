using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class GovernanceAuthority(
    StudyDbContext db,
    IGovernanceProofSource proofSource,
    TimeProvider clock
)
{
    internal async Task<CurrentGovernanceActor> RequireAsync(
        string permission,
        bool superAdmin,
        bool stepUp,
        CancellationToken ct
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Governance authority must be read inside the shared transaction."
            );

        var now = clock.GetUtcNow();
        var proof = await proofSource.ReadCurrentAsync(ct);
        if (
            proof is null
            || proof.UserId == Guid.Empty
            || proof.SessionId == Guid.Empty
            || proof.IssuedAt > now
            || proof.ExpiresAt <= now
            || proof.ExpiresAt > proof.IssuedAt.AddHours(8)
        )
            throw Denied();

        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == proof.UserId, ct);
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == proof.UserId, ct);
        var governance = await db.Set<AccountGovernanceState>()
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == proof.UserId, ct);
        if (
            user is null
            || state is null
            || !EligibleCredentials(user, state)
            || state.IsSuspended
            || user.LockoutEnabled && user.LockoutEnd > now
            || !string.Equals(
                user.SecurityStamp,
                proof.SecurityStamp,
                StringComparison.Ordinal
            )
            || (governance?.AuthorizationEpoch ?? 0) != proof.AuthorizationEpoch
        )
            throw Denied();

        var grants = await CurrentIdentityGrants.ReadGovernanceAsync(
            db,
            user.Id,
            ct
        );
        var structural = GovernancePolicy.IsStructuralSuperAdmin(
            grants,
            true,
            false,
            true
        );
        if (
            !grants.Contains(Permissions.AdminAccess)
            || !grants.Contains(permission)
            || superAdmin && !structural
        )
            throw Denied();

        var scopes = new HashSet<UserManagementScope>();
        if (governance?.AllLearners == true)
            scopes.Add(UserManagementScope.AllLearners);
        if (governance?.AllTeachers == true)
            scopes.Add(UserManagementScope.AllTeachers);
        var actor = new CurrentGovernanceActor(
            user.Id,
            grants,
            scopes,
            structural,
            proof
        );
        if (stepUp)
            RequireStepUp(actor);
        return actor;
    }

    internal void RequireStepUp(CurrentGovernanceActor actor)
    {
        var now = clock.GetUtcNow();
        if (
            actor.Proof.StepUpAt is not { } at
            || at < actor.Proof.IssuedAt
            || at > now
            || at.AddMinutes(5) <= now
        )
            throw new UseCaseException(
                403,
                "identity.step_up_required",
                "Recent privileged verification is required."
            );
    }

    internal async Task RequireLastEligibleAsync(CancellationToken ct)
    {
        // Find candidates through the existing admin.access role claim, then
        // apply exact union/active-role checks. Temporary lockout is not structural.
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
        foreach (var candidate in candidates)
        {
            if (!EligibleCredentials(candidate.User, candidate.State))
                continue;
            var grants = await CurrentIdentityGrants.ReadGovernanceAsync(
                db,
                candidate.User.Id,
                ct
            );
            if (
                GovernancePolicy.IsStructuralSuperAdmin(
                    grants,
                    true,
                    false,
                    true
                )
            )
                return;
        }
        GovernancePolicy.RequireLastStructuralSuperAdmin(0);
    }

    private static bool EligibleCredentials(
        IdentityUser<Guid> user,
        AccountState state
    ) =>
        state.ActivationState == "Active"
        && state.ActivatedAt is not null
        && !string.IsNullOrWhiteSpace(user.UserName)
        && !string.IsNullOrWhiteSpace(user.PasswordHash)
        && !string.IsNullOrWhiteSpace(user.SecurityStamp)
        && (state.AccountKind != "Teacher" && user.EmailConfirmed);

    internal static UseCaseException Denied() =>
        new(
            403,
            "identity.governance_forbidden",
            "Current governance authority is required."
        );
}
