namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public sealed record GovernanceRoleSnapshot(
    Guid Id,
    string? Name,
    string? NormalizedName,
    string? Revision,
    bool IsArchived
);
