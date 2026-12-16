using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

// A request key is spent on both a new session and a resume.
public sealed class SessionStartRequest
{
    private SessionStartRequest() { }

    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public Guid SessionId { get; private set; }
    public string PayloadHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    public static SessionStartRequest Create(
        Guid id,
        Guid enrollmentId,
        string requestKey,
        Guid sessionId,
        string payloadHash,
        DateTimeOffset now
    )
    {
        if (
            id == Guid.Empty
            || enrollmentId == Guid.Empty
            || sessionId == Guid.Empty
        )
            throw new DomainException(
                "learning.invalid_id",
                "Identifiers are required."
            );
        var key = ValidateKey(requestKey, payloadHash);
        return new SessionStartRequest
        {
            Id = id,
            EnrollmentId = enrollmentId,
            RequestKey = key,
            SessionId = sessionId,
            PayloadHash = payloadHash,
            CreatedAt = now,
        };
    }

    internal static string ValidateKey(string requestKey, string payloadHash)
    {
        if (
            string.IsNullOrWhiteSpace(requestKey)
            || requestKey.Trim().Length > 64
        )
            throw new DomainException(
                "learning.invalid_request_key",
                "A request key is required."
            );
        if (string.IsNullOrWhiteSpace(payloadHash) || payloadHash.Length > 64)
            throw new DomainException(
                "learning.invalid_request",
                "A payload hash is required."
            );
        return requestKey.Trim();
    }
}
