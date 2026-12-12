namespace EStudy.Application.Identity.Accounts.Provisioning;

public sealed record AccountRoleSnapshot(
    Guid Id,
    bool IsArchived,
    int ClaimCount,
    IReadOnlySet<string> Permissions,
    bool HasGovernedGrants
);
