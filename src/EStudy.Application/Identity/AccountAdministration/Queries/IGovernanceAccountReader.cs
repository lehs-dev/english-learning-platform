namespace EStudy.Application.Identity.AccountAdministration.Queries;

public interface IGovernanceAccountReader
{
    Task<GovernanceAccountView?> FindAsync(
        Guid userId,
        AccountGovernanceReadScope scope,
        CancellationToken ct
    );
    Task<GovernanceReadResult<GovernanceAccountView>> ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    );
}
