using EStudy.Application.Identity.AccountAdministration.Mutations;

namespace EStudy.Application.Identity.AccountAdministration.Queries;

public sealed record GovernanceRoleReadItem(
    GovernanceRoleSnapshot Role,
    GovernanceRoleClaims Claims,
    bool AssignedToActor
);
