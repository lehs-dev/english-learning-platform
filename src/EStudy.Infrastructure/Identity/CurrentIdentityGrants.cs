using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

// Runtime grants remain restricted to the original allowlist. Archived roles
// are excluded; explicitly governed new codes are only read by internal governance services.
internal static class CurrentIdentityGrants
{
    internal static async Task<IReadOnlySet<string>> ReadAsync(
        StudyDbContext db,
        Guid userId,
        CancellationToken ct
    )
    {
        var claims = await (
            from membership in db.UserRoles.AsNoTracking()
            join role in db.Roles.AsNoTracking()
                on membership.RoleId equals role.Id
            join claim in db.RoleClaims.AsNoTracking()
                on role.Id equals claim.RoleId
            where
                membership.UserId == userId
                && claim.ClaimType == "permission"
                && !db.Set<RoleGovernanceState>()
                    .Any(s => s.RoleId == role.Id && s.ArchivedAt != null)
            select new { claim.ClaimType, claim.ClaimValue }
        ).ToListAsync(ct);

        // SQL Server collation may be case-insensitive; the effective union is exact.
        return claims
            .Where(c =>
                c.ClaimType == "permission"
                && Permissions.IsRuntimeSupported(c.ClaimValue)
            )
            .Select(c => c.ClaimValue!)
            .ToHashSet(StringComparer.Ordinal);
    }

    // Separate internal projection: never union dormant AspNetRoleClaims into new grants.
    internal static async Task<IReadOnlySet<string>> ReadGovernanceAsync(
        StudyDbContext db,
        Guid userId,
        CancellationToken ct
    )
    {
        var current = await ReadAsync(db, userId, ct);
        var activated = await (
            from membership in db.UserRoles.AsNoTracking()
            join grant in db.Set<GovernedRoleGrant>().AsNoTracking()
                on membership.RoleId equals grant.RoleId
            where
                membership.UserId == userId
                && !db.Set<RoleGovernanceState>()
                    .Any(s => s.RoleId == grant.RoleId && s.ArchivedAt != null)
            select grant.PermissionCode
        ).ToListAsync(ct);
        return current
            .Concat(
                activated.Where(code =>
                    Permissions.IsCatalogueMember(code)
                    && !Permissions.IsRuntimeSupported(code)
                )
            )
            .ToHashSet(StringComparer.Ordinal);
    }
}
