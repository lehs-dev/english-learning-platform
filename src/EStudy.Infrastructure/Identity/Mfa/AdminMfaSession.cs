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
}
