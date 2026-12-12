using EStudy.Application.Identity.AccountAdministration.Mutations;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class TeacherPartnershipRoleService(
    ITeacherRoleTemplateReader templates,
    IGovernanceRoleStore roles,
    ITeacherPartnershipUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    public async Task<Guid> RequireAsync(Guid actorId, CancellationToken ct)
    {
        var existing = await templates.FindAsync(ct);
        if (existing is not null)
        {
            if (
                existing.Claims.Count != 1
                || existing.Claims[0].Type != "permission"
                || existing.Claims[0].Value != Permissions.Create
                || !existing.HasActiveGovernanceState
                || !TeacherPermissionTemplate
                    .Grants.ToHashSet(StringComparer.Ordinal)
                    .SetEquals(existing.GovernedPermissions)
                || existing.HasNonTeacherMembers
            )
                throw TeacherPartnershipErrors.Conflict();
            return existing.Id;
        }
        var id = Guid.NewGuid();
        roles.Add(
            new(
                id,
                PortalRoles.PartnerTeacher,
                roles.NormalizeName(PortalRoles.PartnerTeacher),
                Guid.NewGuid().ToString("D"),
                false
            )
        );
        roles.AddRuntimeClaim(id, Permissions.Create);
        foreach (var permission in TeacherPermissionTemplate.Grants)
            roles.AddGovernedGrant(id, permission, actorId, clock.GetUtcNow());
        unitOfWork.AddAudit(
            new(
                actorId,
                TeacherPermissionTemplate.CreationAuditAction,
                "Role",
                id,
                clock.GetUtcNow(),
                Guid.NewGuid(),
                new Dictionary<string, object?>
                {
                    ["permissions"] = TeacherPermissionTemplate.Grants,
                }
            )
        );
        return id;
    }
}
