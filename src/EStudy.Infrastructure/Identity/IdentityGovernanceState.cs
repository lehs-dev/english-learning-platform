using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

// Absence means an existing Identity role is still active; never infer new grants.
internal sealed class RoleGovernanceState
{
    private RoleGovernanceState() { }
    internal RoleGovernanceState(Guid roleId) => RoleId = roleId;

    public Guid RoleId { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }

    internal void Archive(DateTimeOffset now)
    {
        if (ArchivedAt is not null)
            throw new InvalidOperationException("Role is already archived.");
        ArchivedAt = now;
    }
}

// New catalogue grants require explicit records; legacy dormant role claims
// are never copied into this table or made effective by a feature switch.
internal sealed class GovernedRoleGrant
{
    private GovernedRoleGrant() { }

    internal GovernedRoleGrant(Guid roleId, string permissionCode, Guid grantedBy, DateTimeOffset grantedAt)
    {
        if (roleId == Guid.Empty || grantedBy == Guid.Empty ||
            !Permissions.IsCatalogueMember(permissionCode) || Permissions.IsRuntimeSupported(permissionCode))
            throw new ArgumentException("An explicit new catalogue grant and provenance are required.");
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

// Separate from AccountState so existing users without AccountState are not
// silently backfilled as a particular account kind. Missing row = epoch zero,
// no administrative resource scope.
internal sealed class AccountGovernanceState
{
    private AccountGovernanceState() { }
    internal AccountGovernanceState(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public long AuthorizationEpoch { get; private set; }
    public bool AllLearners { get; private set; }
    public bool AllTeachers { get; private set; }

    internal void Advance() => AuthorizationEpoch = checked(AuthorizationEpoch + 1);

    internal void ChangeScopes(bool allLearners, bool allTeachers)
    {
        if (AllLearners == allLearners && AllTeachers == allTeachers)
            return;
        AllLearners = allLearners;
        AllTeachers = allTeachers;
        Advance();
    }
}

// Raw reason is restricted governance data, not a public/audit projection.
internal sealed class AccountSuspensionEvent
{
    private AccountSuspensionEvent() { }

    internal AccountSuspensionEvent(Guid userId, Guid actorId, bool suspended, string reason,
        Guid previousRevision, Guid revision, DateTimeOffset occurredAt)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        ActorId = actorId;
        Suspended = suspended;
        Reason = reason.Trim();
        PreviousRevision = previousRevision;
        Revision = revision;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ActorId { get; private set; }
    public bool Suspended { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid PreviousRevision { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
