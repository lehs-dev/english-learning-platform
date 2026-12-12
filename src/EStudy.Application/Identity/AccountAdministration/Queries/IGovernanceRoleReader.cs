namespace EStudy.Application.Identity.AccountAdministration.Queries;

public interface IGovernanceRoleReader
{
    Task<GovernanceReadResult<GovernanceRoleReadItem>> ReadAsync(
        Guid actorId,
        int offset,
        int size,
        CancellationToken ct
    );
}
