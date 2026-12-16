namespace EStudy.Application.Engagement;

public sealed record StudyDayAccount(
    bool EmailConfirmed,
    bool LockoutEnabled,
    DateTimeOffset? LockoutEnd,
    bool HasState,
    bool IsSuspended,
    string? ActivationState,
    string? AccountKind
);
