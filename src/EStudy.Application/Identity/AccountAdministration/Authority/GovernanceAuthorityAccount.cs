namespace EStudy.Application.Identity;

public sealed record GovernanceAuthorityAccount(
    Guid UserId,
    bool HasCredentials,
    string? SecurityStamp,
    bool EmailConfirmed,
    string AccountKind,
    string ActivationState,
    DateTimeOffset? ActivatedAt,
    bool IsSuspended,
    bool LockoutEnabled,
    DateTimeOffset? LockoutEnd,
    long AuthorizationEpoch,
    IReadOnlySet<UserManagementScope> Scopes
);
