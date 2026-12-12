using System.Security.Cryptography;
using System.Text.Json;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaFactor
{
    private AdminMfaFactor() { }
    internal AdminMfaFactor(Guid userId) => UserId = userId;
    public Guid UserId { get; private set; }
    public string ProtectedSecret { get; private set; } = null!;
    public long LastAcceptedStep { get; private set; } = -1;
    public string RecoveryHashes { get; private set; } = "[]";
    public DateTimeOffset UpdatedAt { get; private set; }

    internal string[] Replace(string protectedSecret, long acceptedStep, DateTimeOffset now)
    {
        ProtectedSecret = protectedSecret;
        LastAcceptedStep = acceptedStep;
        UpdatedAt = now;
        var codes = Enumerable.Range(0, 10).Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).ToArray();
        RecoveryHashes = JsonSerializer.Serialize(codes.Select(TotpCodes.RecoveryHash));
        return codes;
    }

    internal void ConsumeStep(long step, DateTimeOffset now)
    {
        if (step <= LastAcceptedStep)
            throw new InvalidOperationException("TOTP step already consumed.");
        LastAcceptedStep = step;
        UpdatedAt = now;
    }

    internal bool ConsumeRecovery(string? code, DateTimeOffset now)
    {
        if (code is not { Length: 32 } || code.Any(c => !Uri.IsHexDigit(c)))
            return false;
        var hash = Convert.FromHexString(TotpCodes.RecoveryHash(code));
        var stored = JsonSerializer.Deserialize<List<string>>(RecoveryHashes) ?? [];
        var index = stored.FindIndex(value => CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(value)));
        if (index < 0)
            return false;
        stored.RemoveAt(index);
        RecoveryHashes = JsonSerializer.Serialize(stored);
        UpdatedAt = now;
        return true;
    }
}

internal sealed class AdminMfaSession
{
    private AdminMfaSession() { }
    internal AdminMfaSession(Guid sessionId, Guid userId, string stamp, long epoch)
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
        UserId == userId && RevokedAt is null && SecurityStamp == stamp && AuthorizationEpoch == epoch;

    internal void Rebind(string stamp, long epoch)
    {
        if (RevokedAt.HasValue)
            throw new InvalidOperationException("Session revoked.");
        SecurityStamp = stamp;
        AuthorizationEpoch = epoch;
        ClearChallenge();
        ClearProof();
    }

    internal void Start(Guid challengeId, string kind, DateTimeOffset now, string? protectedSecret, bool passwordVerified)
    {
        ChallengeId = challengeId;
        ChallengeKind = kind;
        ChallengeExpiresAt = now.AddMinutes(5);
        PendingProtectedSecret = protectedSecret;
        PasswordVerifiedAt = passwordVerified ? now : null;
    }

    internal void IssueProof(long epoch, DateTimeOffset now, DateTimeOffset sessionExpiry)
    {
        AuthorizationEpoch = epoch;
        ProofIssuedAt = now;
        ProofExpiresAt = now.AddHours(8) < sessionExpiry ? now.AddHours(8) : sessionExpiry;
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

internal sealed class AdminMfaThrottle
{
    private AdminMfaThrottle() { }
    internal AdminMfaThrottle(Guid userId) => UserId = userId;
    public Guid UserId { get; private set; }
    public string Failures { get; private set; } = "[]";

    private List<DateTimeOffset> Recent(DateTimeOffset now) =>
        (JsonSerializer.Deserialize<List<DateTimeOffset>>(Failures) ?? []).Where(at => at > now.AddMinutes(-5)).ToList();

    internal bool Limited(DateTimeOffset now) => Recent(now).Count >= 5;
    internal void Failed(DateTimeOffset now)
    {
        var recent = Recent(now);
        if (recent.Count < 5)
            recent.Add(now);
        Failures = JsonSerializer.Serialize(recent);
    }
}
