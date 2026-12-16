namespace EStudy.Application.Identity.Accounts.Profiles;

public sealed record AccountProfileResponse(
    Guid Id,
    string? Email,
    string? Name,
    string Kind,
    string ActivationState,
    bool IsSuspended,
    DateTimeOffset? JoinedAt
);
