using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class SqlTeacherRoleTemplateReader(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users
) : ITeacherRoleTemplateReader
{
    public async Task<TeacherRoleTemplateSnapshot?> FindAsync(
        CancellationToken ct
    )
    {
        var normalized = users.NormalizeName(PortalRoles.PartnerTeacher);
        var role = await db.Roles.SingleOrDefaultAsync(
            role => role.NormalizedName == normalized,
            ct
        );
        if (role is null)
            return null;
        var claims = await db
            .RoleClaims.Where(claim => claim.RoleId == role.Id)
            .Select(claim => new GovernanceRoleClaim(
                claim.ClaimType,
                claim.ClaimValue
            ))
            .ToArrayAsync(ct);
        var active = await db.Set<RoleGovernanceState>()
            .AnyAsync(
                state => state.RoleId == role.Id && state.ArchivedAt == null,
                ct
            );
        var governed = await db.Set<GovernedRoleGrant>()
            .Where(grant => grant.RoleId == role.Id)
            .Select(grant => grant.PermissionCode)
            .ToArrayAsync(ct);
        var nonTeachers = await db.UserRoles.AnyAsync(
            member =>
                member.RoleId == role.Id
                && !db.AccountStates.Any(state =>
                    state.UserId == member.UserId
                    && state.AccountKind == "Teacher"
                ),
            ct
        );
        return new(
            role.Id,
            claims,
            governed.ToHashSet(StringComparer.Ordinal),
            active,
            nonTeachers
        );
    }
}
