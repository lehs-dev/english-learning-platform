using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class RoleInventory(StudyDbContext db) : IRoleInventory
{
    public async Task<RoleInventoryPage> ListAsync(
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var roles = await db
            .Roles.AsNoTracking()
            .Where(r =>
                !db.Set<RoleGovernanceState>()
                    .Any(s => s.RoleId == r.Id && s.ArchivedAt != null)
            )
            .OrderBy(r => r.NormalizedName)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct);
        var hasMore = roles.Count > pageSize;
        var visible = roles.Take(pageSize).ToArray();
        var ids = visible.Select(r => r.Id).ToArray();
        var claims = await db
            .RoleClaims.AsNoTracking()
            .Where(c => ids.Contains(c.RoleId) && c.ClaimType == "permission")
            .Select(c => new
            {
                c.RoleId,
                c.ClaimType,
                c.ClaimValue,
            })
            .ToListAsync(ct);
        // SQL collation may be case-insensitive; match the exact effective-grant contract in memory.
        var items = visible
            .Select(r => new RoleInventoryItem(
                r.Id,
                r.Name ?? string.Empty,
                claims
                    .Where(c => c.RoleId == r.Id && c.ClaimType == "permission")
                    .Select(c => c.ClaimValue)
                    .OfType<string>()
                    .Where(Permissions.IsRuntimeSupported)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(code => code, StringComparer.Ordinal)
                    .ToArray()
            ))
            .ToArray();
        return new RoleInventoryPage(
            items,
            Permissions.Catalogue,
            page,
            hasMore
        );
    }
}
