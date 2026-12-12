using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EStudy.Infrastructure.Identity;

// Transactional implementation, intentionally not registered for public HTTP.
// Permission activation and production proof source must be verified first.
internal sealed class GovernanceMutationStore(
    StudyDbContext db,
    IGovernanceProofSource proofSource,
    ILookupNormalizer normalizer,
    StudyDayStore studyDays,
    TimeProvider clock
) : IGovernanceMutations
{
    private readonly GovernanceAuthority authority = new(
        db,
        proofSource,
        clock
    );

    public async Task<GovernedRoleResult> CreateRoleAsync(
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    )
    {
        await using var tx = await BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var codes = ValidatePermissions(actor, permissions);
        var normalized = NormalizeName(name);
        await RequireUniqueNameAsync(normalized, null, ct);
        var role = new IdentityRole<Guid>(name.Trim())
        {
            Id = Guid.NewGuid(),
            NormalizedName = normalized,
            ConcurrencyStamp = NewRevision(),
        };
        db.Roles.Add(role);
        db.Set<RoleGovernanceState>().Add(new(role.Id));
        AddClaims(actor, role.Id, codes);
        Audit(
            actor,
            "roles.create",
            "Role",
            role.Id,
            new { revision = role.ConcurrencyStamp, permissions = codes }
        );
        await CommitAsync(tx, ct);
        return new(role.Id, role.ConcurrencyStamp!, false);
    }

    public async Task<GovernedRoleResult> UpdateRoleAsync(
        Guid roleId,
        string revision,
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    )
    {
        await using var tx = await BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var role = await LoadRoleAsync(roleId, revision, ct);
        await RequireNotOwnRoleAsync(actor, roleId, ct);
        var claims = await ReadEditableClaimsAsync(actor, roleId, ct);
        var codes = ValidatePermissions(actor, permissions);
        var normalized = NormalizeName(name);
        await RequireUniqueNameAsync(normalized, roleId, ct);
        var affected = await db
            .UserRoles.AsNoTracking()
            .Where(m => m.RoleId == roleId)
            .Select(m => m.UserId)
            .ToListAsync(ct);
        var oldCodes = claims
            .Legacy.Select(c => c.ClaimValue!)
            .Concat(claims.Governed.Select(g => g.PermissionCode))
            .ToHashSet(StringComparer.Ordinal);
        if (!oldCodes.SetEquals(codes))
        {
            db.RoleClaims.RemoveRange(claims.Legacy);
            db.Set<GovernedRoleGrant>()
                .RemoveRange(
                    claims.Governed.Where(g =>
                        !codes.Contains(
                            g.PermissionCode,
                            StringComparer.Ordinal
                        )
                    )
                );
            AddClaims(
                actor,
                roleId,
                codes.Where(code =>
                    Permissions.IsRuntimeSupported(code)
                    || !oldCodes.Contains(code)
                )
            );
            await AuthorizationEpochs.AdvanceAsync(db, affected, ct);
        }
        role.Name = name.Trim();
        role.NormalizedName = normalized;
        role.ConcurrencyStamp = NewRevision();
        Audit(
            actor,
            "roles.update",
            "Role",
            role.Id,
            new
            {
                previousRevision = revision,
                revision = role.ConcurrencyStamp,
                permissions = codes,
                affectedUsers = oldCodes.SetEquals(codes) ? 0 : affected.Count,
            }
        );
        await CommitAsync(tx, ct);
        return new(role.Id, role.ConcurrencyStamp!, false);
    }

    public async Task<GovernedRoleResult> ArchiveRoleAsync(
        Guid roleId,
        string revision,
        CancellationToken ct
    )
    {
        await using var tx = await BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var role = await LoadRoleAsync(roleId, revision, ct);
        await RequireNotOwnRoleAsync(actor, roleId, ct);
        _ = await ReadEditableClaimsAsync(actor, roleId, ct);
        if (await db.UserRoles.AnyAsync(m => m.RoleId == roleId, ct))
            throw Conflict(
                "identity.role_has_members",
                "A role with memberships cannot be archived."
            );
        var state = await db.Set<RoleGovernanceState>().FindAsync([roleId], ct);
        if (state is null)
        {
            state = new(roleId);
            db.Set<RoleGovernanceState>().Add(state);
        }
        state.Archive(clock.GetUtcNow());
        role.ConcurrencyStamp = NewRevision();
        Audit(
            actor,
            "roles.archive",
            "Role",
            role.Id,
            new
            {
                previousRevision = revision,
                revision = role.ConcurrencyStamp,
            }
        );
        await CommitAsync(tx, ct);
        return new(role.Id, role.ConcurrencyStamp!, true);
    }

    public async Task<GovernedMembershipResult> ChangeMembershipAsync(
        Guid userId,
        Guid roleId,
        string roleRevision,
        long expectedEpoch,
        bool assign,
        CancellationToken ct
    )
    {
        await using var tx = await BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.AssignRoles,
            true,
            true,
            ct
        );
        if (actor.UserId == userId)
            throw GovernanceAuthority.Denied();
        var role = await LoadRoleAsync(roleId, roleRevision, ct);
        _ = await ReadEditableClaimsAsync(actor, roleId, ct);
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == userId, ct)
            ?? throw Missing();
        var targetGrants = await CurrentIdentityGrants.ReadGovernanceAsync(
            db,
            userId,
            ct
        );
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
            throw Missing();
        if (assign && (state.IsSuspended || state.ActivationState != "Active"))
            throw GovernanceAuthority.Denied();
        var epoch = await AuthorizationEpochs.ReadAsync(db, userId, ct);
        if (epoch != expectedEpoch)
            throw Conflict(
                "identity.stale_epoch",
                "Refresh the target account and retry."
            );

        var membership = await db.UserRoles.SingleOrDefaultAsync(
            m => m.UserId == userId && m.RoleId == roleId,
            ct
        );
        if (assign == (membership is not null))
            throw Conflict(
                "identity.membership_conflict",
                "Membership already has the requested state."
            );
        if (assign)
            db.UserRoles.Add(
                new IdentityUserRole<Guid> { UserId = userId, RoleId = roleId }
            );
        else
            db.UserRoles.Remove(membership!);
        role.ConcurrencyStamp = NewRevision();
        await AuthorizationEpochs.AdvanceAsync(db, [userId], ct);
        Audit(
            actor,
            assign ? "roles.assign" : "roles.revoke",
            "Account",
            userId,
            new
            {
                roleId,
                previousRoleRevision = roleRevision,
                roleRevision = role.ConcurrencyStamp,
                authorizationEpoch = checked(epoch + 1),
            }
        );
        await CommitAsync(tx, ct);
        return new(roleId, role.ConcurrencyStamp!, userId, checked(epoch + 1));
    }

    public async Task<GovernedSuspensionResult> ChangeSuspensionAsync(
        Guid userId,
        Guid revision,
        bool suspend,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await BeginAsync(ct);
        var actor = await authority.RequireAsync(
            suspend ? Permissions.SuspendUsers : Permissions.ReinstateUsers,
            false,
            false,
            ct
        );
        var result = await StageSuspensionAsync(
            actor,
            userId,
            revision,
            suspend,
            reason,
            ct
        );
        await CommitAsync(tx, ct);
        return result;
    }

    // Shared mutation for both ordinary account governance and a scoped
    // dispute resolution. Callers must hold the outer governance transaction.
    internal async Task<GovernedSuspensionResult> StageSuspensionAsync(
        CurrentGovernanceActor actor,
        Guid userId,
        Guid revision,
        bool suspend,
        string reason,
        CancellationToken ct
    )
    {
        await GovernanceSecurityTransaction.RequireHeldAsync(db, ct);
        if (actor.UserId == userId)
            throw GovernanceAuthority.Denied();
        var targetKind = await db
            .AccountStates.AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => s.AccountKind)
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();
        if (targetKind == "Learner")
            await studyDays.AcquireAsync(userId, ct);
        var state = await db.AccountStates.SingleOrDefaultAsync(
            s => s.UserId == userId,
            ct
        ) ?? throw Missing();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw Missing();
        var grants = await CurrentIdentityGrants.ReadGovernanceAsync(
            db,
            userId,
            ct
        );
        if (
            !GovernancePolicy.CanManageAccount(
                actor.Grants,
                actor.StructuralSuperAdmin,
                actor.Scopes,
                grants,
                state.AccountKind,
                suspend,
                false
            )
        )
            throw Missing();
        if (
            state.AccountKind == "Admin"
            || grants.Contains(Permissions.AdminAccess)
        )
            authority.RequireStepUp(actor);

        var epoch = await AuthorizationEpochs.ReadAsync(db, userId, ct);
        var now = clock.GetUtcNow();
        state.ChangeSuspension(actor.UserId, revision, suspend, reason, now);
        // Both directions invalidate old cookies; no session or grant restoration.
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = NewRevision();
        await AuthorizationEpochs.AdvanceAsync(db, [userId], ct);
        var change = new AccountSuspensionEvent(
            userId,
            actor.UserId,
            suspend,
            reason,
            revision,
            state.Rev,
            now
        );
        db.Set<AccountSuspensionEvent>().Add(change);
        Audit(
            actor,
            suspend ? Permissions.SuspendUsers : Permissions.ReinstateUsers,
            "Account",
            userId,
            new
            {
                eventId = change.Id,
                previousRevision = revision,
                revision = state.Rev,
                authorizationEpoch = checked(epoch + 1),
            }
        );
        return new(userId, state.Rev, suspend, checked(epoch + 1));
    }

    private async Task<IDbContextTransaction> BeginAsync(CancellationToken ct)
    {
        if (db.ChangeTracker.HasChanges())
            throw new InvalidOperationException(
                "Governance requires a clean unit of work."
            );
        db.ChangeTracker.Clear();
        return await GovernanceSecurityTransaction.BeginAsync(db, ct);
    }

    private async Task CommitAsync(
        IDbContextTransaction tx,
        CancellationToken ct
    )
    {
        try
        {
            await db.SaveChangesAsync(ct);
            await authority.RequireLastEligibleAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict(
                "identity.governance_conflict",
                "Security state changed. Refresh and retry."
            );
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw Conflict(
                "identity.governance_conflict",
                "Security state conflicts with an existing record."
            );
        }
    }

    private async Task<IdentityRole<Guid>> LoadRoleAsync(
        Guid roleId,
        string revision,
        CancellationToken ct
    )
    {
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == roleId, ct)
            ?? throw Missing();
        if (
            role.NormalizedName == normalizer.NormalizeName("Learner")
            || role.NormalizedName
                == normalizer.NormalizeName(TeacherPartnershipStore.TeacherRole)
        )
            throw GovernanceAuthority.Denied();
        if (
            await db.Set<RoleGovernanceState>()
                .AnyAsync(s => s.RoleId == roleId && s.ArchivedAt != null, ct)
        )
            throw Conflict(
                "identity.role_archived",
                "Archived role cannot be modified or assigned."
            );
        if (
            string.IsNullOrEmpty(revision)
            || !string.Equals(
                role.ConcurrencyStamp,
                revision,
                StringComparison.Ordinal
            )
        )
            throw Conflict(
                "identity.stale_role_revision",
                "Refresh the role and retry."
            );
        return role;
    }

    private async Task RequireNotOwnRoleAsync(
        CurrentGovernanceActor actor,
        Guid roleId,
        CancellationToken ct
    )
    {
        if (
            await db.UserRoles.AnyAsync(
                m => m.RoleId == roleId && m.UserId == actor.UserId,
                ct
            )
        )
            throw GovernanceAuthority.Denied();
    }

    private async Task<(
        IdentityRoleClaim<Guid>[] Legacy,
        GovernedRoleGrant[] Governed
    )> ReadEditableClaimsAsync(
        CurrentGovernanceActor actor,
        Guid roleId,
        CancellationToken ct
    )
    {
        // Dormant/unknown claims and protected bundles remain noneditable.
        var governed = await db.Set<GovernedRoleGrant>()
            .Where(g => g.RoleId == roleId)
            .ToArrayAsync(ct);
        var claims = await db
            .RoleClaims.Where(c => c.RoleId == roleId)
            .ToArrayAsync(ct);
        if (
            claims.Any(c =>
                c.ClaimType != "permission"
                || !Permissions.IsRuntimeSupported(c.ClaimValue)
            )
            || governed.Any(g =>
                !Permissions.IsGovernedDelegationEnabled(g.PermissionCode)
            )
            || !GovernancePolicy.CanDelegate(
                actor.Grants,
                claims
                    .Select(c => c.ClaimValue!)
                    .Concat(governed.Select(g => g.PermissionCode))
            )
        )
            throw GovernanceAuthority.Denied();
        return (claims, governed);
    }

    private static string[] ValidatePermissions(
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
        // This first slice permits only already supported non-protected grants.
        // New identifiers require separate governed activation and runtime acceptance.
        if (
            permissions.Any(code =>
                !Permissions.IsGovernedDelegationEnabled(code)
            ) || !GovernancePolicy.CanDelegate(actor.Grants, permissions)
        )
            throw GovernanceAuthority.Denied();
        return permissions
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
    }

    private string NormalizeName(string name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        var normalized = normalizer.NormalizeName(trimmed);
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
        if (
            normalized == normalizer.NormalizeName("Learner")
            || normalized
                == normalizer.NormalizeName(TeacherPartnershipStore.TeacherRole)
        )
            throw GovernanceAuthority.Denied();
        return normalized;
    }

    private async Task RequireUniqueNameAsync(
        string normalized,
        Guid? except,
        CancellationToken ct
    )
    {
        var query = db.Roles.Where(r => r.NormalizedName == normalized);
        if (except is { } id)
            query = query.Where(r => r.Id != id);
        if (await query.AnyAsync(ct))
            throw Conflict(
                "identity.role_name_taken",
                "Role name is already reserved."
            );
    }

    private void AddClaims(
        CurrentGovernanceActor actor,
        Guid roleId,
        IEnumerable<string> codes
    )
    {
        foreach (var code in codes)
            if (Permissions.IsRuntimeSupported(code))
                db.RoleClaims.Add(
                    new IdentityRoleClaim<Guid>
                    {
                        RoleId = roleId,
                        ClaimType = "permission",
                        ClaimValue = code,
                    }
                );
            else
                db.Set<GovernedRoleGrant>()
                    .Add(new(roleId, code, actor.UserId, clock.GetUtcNow()));
    }

    private void Audit(
        CurrentGovernanceActor actor,
        string action,
        string type,
        Guid target,
        object safeDetails
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.UserId,
                    action,
                    type,
                    target,
                    clock.GetUtcNow(),
                    Guid.NewGuid(),
                    safeDetails
                )
            );

    private static string NewRevision() => Guid.NewGuid().ToString("D");

    private static UseCaseException Conflict(string code, string message) =>
        new(409, code, message);

    private static UseCaseException Missing() =>
        new(
            404,
            "identity.governance_target_not_found",
            "Governance target not found."
        );
}
