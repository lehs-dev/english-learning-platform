using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

// UC-06 review fix (PR #12 item 1): a start request's key must be
// recorded for every outcome, not only when a session is created.
// A resume returns an existing session, so without this row the key
// would stay free and could later be reused for a different lesson.
// The row maps (EnrollmentId, RequestKey) to the session that answered
// the request plus the payload hash, so a retry returns the same
// session and a conflicting reuse is a 409.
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
        return new SessionStartRequest
        {
            Id = id,
            EnrollmentId = enrollmentId,
            RequestKey = requestKey.Trim(),
            SessionId = sessionId,
            PayloadHash = payloadHash,
            CreatedAt = now,
        };
    }
}
