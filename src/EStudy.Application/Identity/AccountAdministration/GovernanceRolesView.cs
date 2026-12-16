namespace EStudy.Application.Identity;

public sealed record GovernanceRolesView(
    AccountGovernancePage<GovernanceRoleView> Roles,
    IReadOnlyList<string> Grantable
);
