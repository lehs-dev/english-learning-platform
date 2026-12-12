namespace EStudy.Infrastructure.Identity;

// Internal trusted-session port. Its production implementation must validate
// session ownership and persisted MFA proof. No runtime registration yet.
internal sealed record GovernanceSessionProof(
    Guid UserId,
    Guid SessionId,
    string SecurityStamp,
    long AuthorizationEpoch,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? StepUpAt
);
