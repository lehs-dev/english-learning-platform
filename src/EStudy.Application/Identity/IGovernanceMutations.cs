namespace EStudy.Application.Identity;

public interface IGovernanceMutations
{
    Task<GovernedRoleResult> CreateRoleAsync(
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    );
    Task<GovernedRoleResult> UpdateRoleAsync(
        Guid roleId,
        string revision,
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    );
    Task<GovernedRoleResult> ArchiveRoleAsync(
        Guid roleId,
        string revision,
        CancellationToken ct
    );
    Task<GovernedMembershipResult> ChangeMembershipAsync(
        Guid userId,
        Guid roleId,
        string roleRevision,
        long expectedEpoch,
        bool assign,
        CancellationToken ct
    );
    Task<GovernedSuspensionResult> ChangeSuspensionAsync(
        Guid userId,
        Guid revision,
        bool suspend,
        string reason,
        CancellationToken ct
    );
}
