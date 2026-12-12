namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaSession
{
    private AdminMfaSession() { }

    internal AdminMfaSession(
        Guid sessionId,
        Guid userId,
        string stamp,
        long epoch
    )
    {
        SessionId = sessionId;
        UserId = userId;
        SecurityStamp = stamp;
        AuthorizationEpoch = epoch;
    }

    public Guid SessionId { get; private set; }
    public Guid UserId { get; private set; }
    public string SecurityStamp { get; private set; } = null!;
    public long AuthorizationEpoch { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ChallengeId { get; private set; }
    public string? ChallengeKind { get; private set; }
    public DateTimeOffset? ChallengeExpiresAt { get; private set; }
    public string? PendingProtectedSecret { get; private set; }
    public DateTimeOffset? PasswordVerifiedAt { get; private set; }
    public DateTimeOffset? ProofIssuedAt { get; private set; }
    public DateTimeOffset? ProofExpiresAt { get; private set; }
    public DateTimeOffset? StepUpAt { get; private set; }

    internal bool Matches(Guid userId, string stamp, long epoch) =>
        UserId == userId
        && RevokedAt is null
        && SecurityStamp == stamp
        && AuthorizationEpoch == epoch;

    internal void Rebind(string stamp, long epoch)
    {
        if (RevokedAt.HasValue)
            throw new InvalidOperationException("Session revoked.");
        SecurityStamp = stamp;
        AuthorizationEpoch = epoch;
        ClearChallenge();
        ClearProof();
    }

    internal void Start(
        Guid challengeId,
        string kind,
        DateTimeOffset now,
        string? protectedSecret,
        bool passwordVerified
    )
    {
        ChallengeId = challengeId;
        ChallengeKind = kind;
        ChallengeExpiresAt = now.AddMinutes(5);
        PendingProtectedSecret = protectedSecret;
        PasswordVerifiedAt = passwordVerified ? now : null;
    }

    internal void IssueProof(
        long epoch,
        DateTimeOffset now,
        DateTimeOffset sessionExpiry
    )
    {
        AuthorizationEpoch = epoch;
        ProofIssuedAt = now;
        ProofExpiresAt =
            now.AddHours(8) < sessionExpiry ? now.AddHours(8) : sessionExpiry;
        StepUpAt = now;
        ClearChallenge();
    }

    internal void Revoke(DateTimeOffset now)
    {
        RevokedAt = now;
        ClearChallenge();
        ClearProof();
    }

    private void ClearChallenge()
    {
        ChallengeId = null;
        ChallengeKind = null;
        ChallengeExpiresAt = null;
        PendingProtectedSecret = null;
        PasswordVerifiedAt = null;
    }

    private void ClearProof()
    {
        ProofIssuedAt = null;
        ProofExpiresAt = null;
        StepUpAt = null;
    }
}
