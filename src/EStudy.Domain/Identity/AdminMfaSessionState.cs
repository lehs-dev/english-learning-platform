namespace EStudy.Domain.Identity;

public sealed record AdminMfaSessionState(
    Guid SessionId,
    Guid UserId,
    string SecurityStamp,
    long AuthorizationEpoch
)
{
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MaximumProofLifetime = TimeSpan.FromHours(
        8
    );

    public DateTimeOffset? RevokedAt { get; init; }
    public Guid? ChallengeId { get; init; }
    public string? ChallengeKind { get; init; }
    public DateTimeOffset? ChallengeExpiresAt { get; init; }
    public string? PendingProtectedSecret { get; init; }
    public DateTimeOffset? PasswordVerifiedAt { get; init; }
    public DateTimeOffset? ProofIssuedAt { get; init; }
    public DateTimeOffset? ProofExpiresAt { get; init; }
    public DateTimeOffset? StepUpAt { get; init; }

    public AdminMfaSessionState Rebind(string stamp, long epoch)
    {
        if (RevokedAt.HasValue)
            throw new InvalidOperationException("Session revoked.");
        return new(SessionId, UserId, stamp, epoch);
    }

    // Starting another challenge preserves a valid proof on the same binding.
    public AdminMfaSessionState StartChallenge(
        Guid challengeId,
        string operation,
        DateTimeOffset now,
        string? protectedSecret
    ) =>
        this with
        {
            ChallengeId = challengeId,
            ChallengeKind = operation,
            ChallengeExpiresAt = now + ChallengeLifetime,
            PendingProtectedSecret = protectedSecret,
            PasswordVerifiedAt = operation == "Verify" ? null : now,
        };

    public AdminMfaSessionState IssueProof(
        long epoch,
        DateTimeOffset now,
        DateTimeOffset sessionExpiry
    )
    {
        var expires = now + MaximumProofLifetime;
        return new(SessionId, UserId, SecurityStamp, epoch)
        {
            RevokedAt = RevokedAt,
            ProofIssuedAt = now,
            ProofExpiresAt = expires < sessionExpiry ? expires : sessionExpiry,
            StepUpAt = now,
        };
    }

    public AdminMfaSessionState Revoke(DateTimeOffset now) =>
        new(SessionId, UserId, SecurityStamp, AuthorizationEpoch)
        {
            RevokedAt = now,
        };
}
