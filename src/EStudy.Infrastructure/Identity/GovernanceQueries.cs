using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class GovernanceQueries(
    StudyDbContext db,
    GovernanceAuthority authority
) : IGovernanceQueries
{
    private const int Size = 30;

    public async Task<GovernanceRolesView> RolesAsync(
        int page,
        CancellationToken ct
    )
    {
        ValidatePage(page);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            false,
            false,
            ct
        );
        var roles = await db
            .Roles.AsNoTracking()
            .OrderBy(x => x.NormalizedName)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * Size)
            .Take(Size + 1)
            .ToListAsync(ct);
        var ids = roles.Take(Size).Select(x => x.Id).ToArray();
        var states = await db.Set<RoleGovernanceState>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.RoleId))
            .ToListAsync(ct);
        var claims = await db
            .RoleClaims.AsNoTracking()
            .Where(x => ids.Contains(x.RoleId))
            .ToListAsync(ct);
        var governed = await db.Set<GovernedRoleGrant>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.RoleId))
            .ToListAsync(ct);
        var own = await db
            .UserRoles.AsNoTracking()
            .Where(x => x.UserId == actor.UserId)
            .Select(x => x.RoleId)
            .ToListAsync(ct);
        var items = roles
            .Take(Size)
            .Select(role =>
            {
                var raw = claims.Where(x => x.RoleId == role.Id).ToArray();
                var explicitGrants = governed
                    .Where(x => x.RoleId == role.Id)
                    .Select(x => x.PermissionCode)
                    .ToArray();
                var codes = raw.Where(x =>
                        x.ClaimType == "permission"
                        && Permissions.IsRuntimeSupported(x.ClaimValue)
                    )
                    .Select(x => x.ClaimValue!)
                    .Concat(explicitGrants)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();
                var archived = states.Any(x =>
                    x.RoleId == role.Id && x.ArchivedAt != null
                );
                var editable =
                    actor.StructuralSuperAdmin
                    && !archived
                    && !own.Contains(role.Id)
                    && role.NormalizedName != "LEARNER"
                    && role.NormalizedName != "TEACHERAUTHORING"
                    && explicitGrants.All(
                        Permissions.IsGovernedDelegationEnabled
                    )
                    && raw.All(x =>
                        x.ClaimType == "permission"
                        && Permissions.IsRuntimeSupported(x.ClaimValue)
                    )
                    && GovernancePolicy.CanDelegate(actor.Grants, codes);
                return new GovernanceRoleView(
                    role.Id,
                    role.Name ?? "",
                    role.ConcurrencyStamp ?? "",
                    archived,
                    editable,
                    codes
                );
            })
            .ToArray();
        var grantable = actor.StructuralSuperAdmin
            ? Permissions
                .Catalogue.Where(code =>
                    Permissions.IsGovernedDelegationEnabled(code)
                    && GovernancePolicy.CanDelegate(actor.Grants, [code])
                )
                .ToArray()
            : [];
        await tx.CommitAsync(ct);
        return new(new(items, page, roles.Count > Size), grantable);
    }

    private IQueryable<AccountState> Scoped(CurrentGovernanceActor actor)
    {
        // Filter before pagination; exact admin.access, active role only.
        var admins =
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
                    .Any(s =>
                        s.RoleId == membership.RoleId && s.ArchivedAt != null
                    )
            select membership.UserId;
        var learners = actor.Scopes.Contains(UserManagementScope.AllLearners);
        var teachers = actor.Scopes.Contains(UserManagementScope.AllTeachers);
        return db
            .AccountStates.AsNoTracking()
            .Where(x =>
                (
                    actor.StructuralSuperAdmin
                    && (x.AccountKind == "Admin" || admins.Contains(x.UserId))
                )
                || (
                    x.AccountKind != "Admin"
                    && !admins.Contains(x.UserId)
                    && (
                        (learners && x.AccountKind == "Learner")
                        || (teachers && x.AccountKind == "Teacher")
                    )
                )
            );
    }

    private async Task<CurrentGovernanceActor> AccountReaderAsync(
        CancellationToken ct
    )
    {
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            false,
            ct
        );
        if (
            !actor.Grants.Contains(Permissions.SuspendUsers)
            && !actor.Grants.Contains(Permissions.ReinstateUsers)
            && !(
                actor.StructuralSuperAdmin
                && actor.Grants.Contains(Permissions.AssignRoles)
            )
        )
            throw GovernanceAuthority.Denied();
        return actor;
    }

    private async Task<GovernanceAccountView[]> ViewsAsync(
        AccountState[] rows,
        CancellationToken ct
    )
    {
        var ids = rows.Select(x => x.UserId).ToArray();
        var epochs = await db.Set<AccountGovernanceState>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.UserId))
            .ToListAsync(ct);
        var memberships = await db
            .UserRoles.AsNoTracking()
            .Where(x => ids.Contains(x.UserId))
            .ToListAsync(ct);
        return rows.Select(x => new GovernanceAccountView(
                x.UserId,
                x.AccountKind,
                x.ActivationState,
                x.IsSuspended,
                x.Rev,
                epochs
                    .SingleOrDefault(y => y.UserId == x.UserId)
                    ?.AuthorizationEpoch
                    ?? 0,
                memberships
                    .Where(y => y.UserId == x.UserId)
                    .Select(y => y.RoleId)
                    .ToArray()
            ))
            .ToArray();
    }

    public async Task<GovernanceAccountView> AccountAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await AccountReaderAsync(ct);
        var row = await Scoped(actor)
            .SingleOrDefaultAsync(x => x.UserId == id, ct)
            ?? throw new UseCaseException(
                404,
                "identity.governance_target_not_found",
                "Governance target not found."
            );
        var result = (await ViewsAsync([row], ct))[0];
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<GovernancePage<GovernanceAccountView>> AccountsAsync(
        int page,
        CancellationToken ct
    )
    {
        ValidatePage(page);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await AccountReaderAsync(ct);
        var rows = await Scoped(actor)
            .OrderBy(x => x.UserId)
            .Skip((page - 1) * Size)
            .Take(Size + 1)
            .ToArrayAsync(ct);
        var result = await ViewsAsync(rows.Take(Size).ToArray(), ct);
        await tx.CommitAsync(ct);
        return new(result, page, rows.Length > Size);
    }

    public async Task<GovernancePage<GovernanceAuditView>> AuditAsync(
        int page,
        CancellationToken ct
    )
    {
        ValidatePage(page);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ReadAudit,
            false,
            false,
            ct
        );
        var ids = Scoped(actor).Select(x => x.UserId);
        // Initially only governance metadata, not application evidence or raw
        // audit details/reasons. Role events are visible to structural admins.
        var rows = await db.Set<GovernanceAuditLog>()
            .AsNoTracking()
            .Where(x =>
                (actor.StructuralSuperAdmin && x.TargetType == "Role")
                || (
                    x.TargetType == "Account"
                    && x.TargetId.HasValue
                    && ids.Contains(x.TargetId.Value)
                )
            )
            .OrderByDescending(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * Size)
            .Take(Size + 1)
            .Select(x => new GovernanceAuditView(
                x.Id,
                x.Action,
                x.TargetType,
                x.TargetId,
                x.ActorId,
                x.OccurredAt,
                x.Outcome
            ))
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(rows.Take(Size).ToArray(), page, rows.Length > Size);
    }

    private static void ValidatePage(int page)
    {
        if (page < 1 || page > int.MaxValue / Size)
            throw new UseCaseException(
                400,
                "identity.invalid_page",
                "Invalid page."
            );
    }
}
