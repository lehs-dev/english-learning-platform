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
