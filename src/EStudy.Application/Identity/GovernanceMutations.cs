namespace EStudy.Application.Identity;

// Actor identity is deliberately absent from the command payload. A future HTTP
// adapter resolves a validated current session and MFA proof on the server.
public sealed record GovernedRoleResult(Guid RoleId, string Revision, bool Archived);
public sealed record GovernedMembershipResult(Guid RoleId, string RoleRevision, Guid UserId, long AuthorizationEpoch);
public sealed record GovernedSuspensionResult(Guid UserId, Guid Revision, bool Suspended, long AuthorizationEpoch);

public interface IGovernanceMutations
{
    Task<GovernedRoleResult> CreateRoleAsync(string name, IReadOnlyList<string> permissions, CancellationToken ct);
    Task<GovernedRoleResult> UpdateRoleAsync(Guid roleId, string revision, string name, IReadOnlyList<string> permissions, CancellationToken ct);
    Task<GovernedRoleResult> ArchiveRoleAsync(Guid roleId, string revision, CancellationToken ct);
    Task<GovernedMembershipResult> ChangeMembershipAsync(Guid userId, Guid roleId, string roleRevision, long expectedEpoch, bool assign, CancellationToken ct);
    Task<GovernedSuspensionResult> ChangeSuspensionAsync(Guid userId, Guid revision, bool suspend, string reason, CancellationToken ct);
}
