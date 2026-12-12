namespace EStudy.Application.Identity;

public interface IGovernanceQueries
{
    Task<GovernanceRolesView> RolesAsync(int page, CancellationToken ct);
    Task<GovernanceAccountView> AccountAsync(Guid id, CancellationToken ct);
    Task<GovernancePage<GovernanceAccountView>> AccountsAsync(
        int page,
        CancellationToken ct
    );
    Task<GovernancePage<GovernanceAuditView>> AuditAsync(
        int page,
        CancellationToken ct
    );
}
