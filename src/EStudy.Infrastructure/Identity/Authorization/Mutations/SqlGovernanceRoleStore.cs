using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Mutations;

internal sealed class SqlGovernanceRoleStore(
    StudyDbContext db,
    ILookupNormalizer normalizer
) : IGovernanceRoleStore
{
    public string? NormalizeName(string name) => normalizer.NormalizeName(name);

    public async Task<GovernanceRoleSnapshot?> FindAsync(
        Guid roleId,
        CancellationToken ct
    )
    {
        var role = await db.Roles.SingleOrDefaultAsync(
            row => row.Id == roleId,
            ct
        );
        return role is null
            ? null
            : new(
                role.Id,
                role.Name,
                role.NormalizedName,
                role.ConcurrencyStamp,
                await db.Set<RoleGovernanceState>()
                    .AnyAsync(
                        state =>
                            state.RoleId == roleId && state.ArchivedAt != null,
                        ct
                    )
            );
    }

    public Task<bool> NameExistsAsync(
        string normalizedName,
        Guid? exceptRoleId,
        CancellationToken ct
    ) =>
        db.Roles.AnyAsync(
            role =>
                role.NormalizedName == normalizedName
                && (!exceptRoleId.HasValue || role.Id != exceptRoleId.Value),
            ct
        );

    public async Task<GovernanceRoleClaims> ReadClaimsAsync(
        Guid roleId,
        CancellationToken ct
    )
    {
        var governed = await db.Set<GovernedRoleGrant>()
            .Where(grant => grant.RoleId == roleId)
            .ToArrayAsync(ct);
        var legacy = await db
            .RoleClaims.Where(claim => claim.RoleId == roleId)
            .ToArrayAsync(ct);
        return new(
            legacy
                .Select(claim => new GovernanceRoleClaim(
                    claim.ClaimType,
                    claim.ClaimValue
                ))
                .ToArray(),
            governed.Select(grant => grant.PermissionCode).ToArray()
        );
    }

    public async Task<IReadOnlyList<Guid>> MembersAsync(
        Guid roleId,
        CancellationToken ct
    ) =>
        await db
            .UserRoles.AsNoTracking()
            .Where(member => member.RoleId == roleId)
            .Select(member => member.UserId)
            .ToListAsync(ct);

    public Task<bool> HasAnyMembersAsync(Guid roleId, CancellationToken ct) =>
        db.UserRoles.AnyAsync(member => member.RoleId == roleId, ct);

    public Task<bool> HasMemberAsync(
        Guid roleId,
        Guid userId,
        CancellationToken ct
    ) =>
        db.UserRoles.AnyAsync(
            member => member.RoleId == roleId && member.UserId == userId,
            ct
        );

    public void Add(GovernanceRoleSnapshot role)
    {
        db.Roles.Add(
            new IdentityRole<Guid>(role.Name!)
            {
                Id = role.Id,
                NormalizedName = role.NormalizedName,
                ConcurrencyStamp = role.Revision,
            }
        );
        db.Set<RoleGovernanceState>().Add(new(role.Id));
    }

    public async Task UpdateAsync(
        GovernanceRoleSnapshot role,
        CancellationToken ct
    )
    {
        var row = await db.Roles.FindAsync([role.Id], ct)
            ?? throw GovernanceMutationErrors.Missing();
        row.Name = role.Name;
        row.NormalizedName = role.NormalizedName;
        row.ConcurrencyStamp = role.Revision;
    }

    public async Task ArchiveAsync(
        Guid roleId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.Set<RoleGovernanceState>().FindAsync([roleId], ct);
        if (state is null)
        {
            state = new(roleId);
            db.Set<RoleGovernanceState>().Add(state);
        }
        state.Archive(now);
    }

    public async Task RemoveClaimsAsync(
        Guid roleId,
        IReadOnlySet<string> retainedGovernedPermissions,
        CancellationToken ct
    )
    {
        var legacy = await db
            .RoleClaims.Where(claim => claim.RoleId == roleId)
            .ToArrayAsync(ct);
        var governed = await db.Set<GovernedRoleGrant>()
            .Where(grant => grant.RoleId == roleId)
            .ToArrayAsync(ct);
        db.RoleClaims.RemoveRange(legacy);
        db.Set<GovernedRoleGrant>()
            .RemoveRange(
                governed.Where(grant =>
                    !retainedGovernedPermissions.Contains(grant.PermissionCode)
                )
            );
    }

    public void AddRuntimeClaim(Guid roleId, string permission) =>
        db.RoleClaims.Add(
            new IdentityRoleClaim<Guid>
            {
                RoleId = roleId,
                ClaimType = "permission",
                ClaimValue = permission,
            }
        );

    public void AddGovernedGrant(
        Guid roleId,
        string permission,
        Guid actorId,
        DateTimeOffset now
    ) => db.Set<GovernedRoleGrant>().Add(new(roleId, permission, actorId, now));

    public async Task SetMembershipAsync(
        Guid roleId,
        Guid userId,
        bool assign,
        CancellationToken ct
    )
    {
        if (assign)
            db.UserRoles.Add(
                new IdentityUserRole<Guid> { RoleId = roleId, UserId = userId }
            );
        else
        {
            var membership = await db.UserRoles.SingleAsync(
                member => member.RoleId == roleId && member.UserId == userId,
                ct
            );
            db.UserRoles.Remove(membership);
        }
    }
}
