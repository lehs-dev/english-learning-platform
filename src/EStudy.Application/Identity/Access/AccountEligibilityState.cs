namespace EStudy.Application.Identity.Access;

public sealed record AccountEligibilityState(
    string AccountKind,
    string ActivationState,
    DateTimeOffset? ActivatedAt,
    bool IsSuspended
);
