namespace EStudy.Application.Identity;

public sealed record GovernanceRolesView(
    GovernancePage<GovernanceRoleView> Roles,
    IReadOnlyList<string> Grantable
);
