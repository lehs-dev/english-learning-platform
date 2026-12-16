namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public sealed record GovernanceRoleClaims(
    IReadOnlyList<GovernanceRoleClaim> Legacy,
    IReadOnlyList<string> Governed
);
