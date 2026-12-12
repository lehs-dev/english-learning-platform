using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Queries;

internal sealed class SqlGovernanceRoleReader(StudyDbContext db)
    : IGovernanceRoleReader
{
    public async Task<GovernanceReadResult<GovernanceRoleReadItem>> ReadAsync(
        Guid actorId,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        var roles = await db
            .Roles.AsNoTracking()
            .OrderBy(role => role.NormalizedName)
            .ThenBy(role => role.Id)
            .Skip(offset)
            .Take(size + 1)
            .ToListAsync(ct);
        var ids = roles.Take(size).Select(role => role.Id).ToArray();
        var states = await db.Set<RoleGovernanceState>()
            .AsNoTracking()
            .Where(state => ids.Contains(state.RoleId))
            .ToListAsync(ct);
        var claims = await db
            .RoleClaims.AsNoTracking()
            .Where(claim => ids.Contains(claim.RoleId))
            .ToListAsync(ct);
        var governed = await db.Set<GovernedRoleGrant>()
            .AsNoTracking()
            .Where(grant => ids.Contains(grant.RoleId))
            .ToListAsync(ct);
        var own = await db
            .UserRoles.AsNoTracking()
            .Where(membership => membership.UserId == actorId)
            .Select(membership => membership.RoleId)
            .ToListAsync(ct);
        var items = roles
            .Take(size)
            .Select(role => new GovernanceRoleReadItem(
                new(
                    role.Id,
                    role.Name,
                    role.NormalizedName,
                    role.ConcurrencyStamp,
                    states.Any(state =>
                        state.RoleId == role.Id && state.ArchivedAt != null
                    )
                ),
                new(
                    claims
                        .Where(claim => claim.RoleId == role.Id)
                        .Select(claim => new GovernanceRoleClaim(
                            claim.ClaimType,
                            claim.ClaimValue
                        ))
                        .ToArray(),
                    governed
                        .Where(grant => grant.RoleId == role.Id)
                        .Select(grant => grant.PermissionCode)
                        .ToArray()
                ),
                own.Contains(role.Id)
            ))
            .ToArray();
        return new(items, roles.Count > size);
    }
}
