namespace EStudy.Application.Identity;

public interface IAccountGovernanceQueries
{
    Task<GovernanceRolesView> RolesAsync(int page, CancellationToken ct);
    Task<GovernanceAccountView> AccountAsync(Guid id, CancellationToken ct);
    Task<AccountGovernancePage<GovernanceAccountView>> AccountsAsync(
        int page,
        CancellationToken ct
    );
    Task<AccountGovernancePage<GovernanceAuditView>> AuditAsync(
        int page,
        CancellationToken ct
    );
}
