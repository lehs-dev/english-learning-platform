namespace EStudy.Application.Identity;

public sealed record AdminMfaAccount(
    bool EmailConfirmed,
    bool HasPassword,
    string? SecurityStamp,
    bool LockoutEnabled,
    DateTimeOffset? LockoutEnd,
    string AccountKind,
    string ActivationState,
    DateTimeOffset? ActivatedAt,
    bool IsSuspended
);
