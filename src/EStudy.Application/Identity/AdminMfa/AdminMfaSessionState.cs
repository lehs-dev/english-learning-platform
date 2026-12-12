namespace EStudy.Application.Identity;

public sealed record AdminMfaSessionState(
    Guid SessionId,
    Guid UserId,
    string SecurityStamp,
    long AuthorizationEpoch,
    DateTimeOffset? RevokedAt,
    Guid? ChallengeId,
    string? ChallengeKind,
    DateTimeOffset? ChallengeExpiresAt,
    string? PendingProtectedSecret,
    DateTimeOffset? PasswordVerifiedAt,
    DateTimeOffset? ProofIssuedAt,
    DateTimeOffset? ProofExpiresAt,
    DateTimeOffset? StepUpAt
);
