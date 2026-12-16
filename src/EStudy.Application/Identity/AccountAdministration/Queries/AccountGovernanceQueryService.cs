using EStudy.Application.Common;

namespace EStudy.Application.Identity.AccountAdministration.Queries;

public sealed class AccountGovernanceQueryService(
    IAuthorizationContext context,
    AccountGovernanceAuthority authority,
    IGovernanceRoleReader roles,
    IGovernanceAccountReader accounts,
    IGovernanceAuditReader audit
) : IAccountGovernanceQueries
{
    public async Task<GovernanceRolesView> RolesAsync(
        int page,
        CancellationToken ct
    )
    {
        AccountGovernanceReadPolicy.ValidatePage(page);
        await using var transaction = await context.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            false,
            false,
            ct
        );
        var result = await roles.ReadAsync(
            actor.UserId,
            Offset(page),
            AccountGovernanceReadPolicy.PageSize,
            ct
        );
        var items = result
            .Items.Select(item =>
                AccountGovernanceReadPolicy.RoleView(actor, item)
            )
            .ToArray();
        var grantable = AccountGovernanceReadPolicy.Grantable(actor);
        await transaction.CommitAsync(ct);
        return new(new(items, page, result.HasMore), grantable);
    }

    public async Task<GovernanceAccountView> AccountAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var transaction = await context.BeginAsync(ct);
        var actor = await RequireAccountReaderAsync(ct);
        var result = await accounts.FindAsync(
            id,
            AccountGovernanceReadScope.For(actor),
            ct
        )
            ?? throw new UseCaseException(
                404,
                "identity.governance_target_not_found",
                "Governance target not found."
            );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<
        AccountGovernancePage<GovernanceAccountView>
    > AccountsAsync(int page, CancellationToken ct)
    {
        AccountGovernanceReadPolicy.ValidatePage(page);
        await using var transaction = await context.BeginAsync(ct);
        var actor = await RequireAccountReaderAsync(ct);
        var result = await accounts.ReadAsync(
            AccountGovernanceReadScope.For(actor),
            Offset(page),
            AccountGovernanceReadPolicy.PageSize,
            ct
        );
        await transaction.CommitAsync(ct);
        return new(result.Items, page, result.HasMore);
    }

    public async Task<AccountGovernancePage<GovernanceAuditView>> AuditAsync(
        int page,
        CancellationToken ct
    )
    {
        AccountGovernanceReadPolicy.ValidatePage(page);
        await using var transaction = await context.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ReadAudit,
            false,
            false,
            ct
        );
        var result = await audit.ReadAsync(
            AccountGovernanceReadScope.For(actor),
            Offset(page),
            AccountGovernanceReadPolicy.PageSize,
            ct
        );
        await transaction.CommitAsync(ct);
        return new(result.Items, page, result.HasMore);
    }

    private async Task<CurrentGovernanceActor> RequireAccountReaderAsync(
        CancellationToken ct
    )
    {
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            false,
            ct
        );
        AccountGovernanceReadPolicy.RequireAccountReader(actor);
        return actor;
    }

    private static int Offset(int page) =>
        (page - 1) * AccountGovernanceReadPolicy.PageSize;
}
