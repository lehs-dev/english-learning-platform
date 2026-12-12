namespace EStudy.Application.Identity.AccountAdministration.Queries;

public interface IGovernanceAuditReader
{
    Task<GovernanceReadResult<GovernanceAuditView>> ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    );
}
