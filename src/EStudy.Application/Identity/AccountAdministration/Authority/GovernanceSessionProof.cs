namespace EStudy.Application.Identity;

// Verified server-side session proof. Implementations validate session ownership
// and persisted MFA state before constructing this value.
public sealed record GovernanceSessionProof(
    Guid UserId,
    Guid SessionId,
    string SecurityStamp,
    long AuthorizationEpoch,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? StepUpAt
);
