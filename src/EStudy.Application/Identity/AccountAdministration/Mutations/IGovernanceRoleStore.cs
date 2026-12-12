namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public interface IGovernanceRoleStore
{
    string? NormalizeName(string name);
    Task<GovernanceRoleSnapshot?> FindAsync(Guid roleId, CancellationToken ct);
    Task<bool> NameExistsAsync(
        string normalizedName,
        Guid? exceptRoleId,
        CancellationToken ct
    );
    Task<GovernanceRoleClaims> ReadClaimsAsync(
        Guid roleId,
        CancellationToken ct
    );
    Task<IReadOnlyList<Guid>> MembersAsync(Guid roleId, CancellationToken ct);
    Task<bool> HasAnyMembersAsync(Guid roleId, CancellationToken ct);
    Task<bool> HasMemberAsync(Guid roleId, Guid userId, CancellationToken ct);
    void Add(GovernanceRoleSnapshot role);
    Task UpdateAsync(GovernanceRoleSnapshot role, CancellationToken ct);
    Task ArchiveAsync(Guid roleId, DateTimeOffset now, CancellationToken ct);
    Task RemoveClaimsAsync(
        Guid roleId,
        IReadOnlySet<string> retainedGovernedPermissions,
        CancellationToken ct
    );
    void AddRuntimeClaim(Guid roleId, string permission);
    void AddGovernedGrant(
        Guid roleId,
        string permission,
        Guid actorId,
        DateTimeOffset now
    );
    Task SetMembershipAsync(
        Guid roleId,
        Guid userId,
        bool assign,
        CancellationToken ct
    );
}
