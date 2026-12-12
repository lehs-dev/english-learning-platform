using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

// New catalogue grants require explicit records; legacy dormant role claims
// are never copied into this table or made effective by a feature switch.
internal sealed class GovernedRoleGrant
{
    private GovernedRoleGrant() { }

    internal GovernedRoleGrant(
        Guid roleId,
        string permissionCode,
        Guid grantedBy,
        DateTimeOffset grantedAt
    )
    {
        if (
            roleId == Guid.Empty
            || grantedBy == Guid.Empty
            || !Permissions.IsCatalogueMember(permissionCode)
            || Permissions.IsRuntimeSupported(permissionCode)
        )
            throw new ArgumentException(
                "An explicit new catalogue grant and provenance are required."
            );
        RoleId = roleId;
        PermissionCode = permissionCode;
        GrantedBy = grantedBy;
        GrantedAt = grantedAt;
    }

    public Guid RoleId { get; private set; }
    public string PermissionCode { get; private set; } = null!;
    public Guid GrantedBy { get; private set; }
    public DateTimeOffset GrantedAt { get; private set; }
}
