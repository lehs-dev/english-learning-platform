using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public sealed class CourseVersionAccessBlock
{
    private CourseVersionAccessBlock() { }

    public Guid Id { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid VersionRevision { get; private set; }
    public Guid ActorId { get; private set; }
    public ContentAccessBlockKind Kind { get; private set; }
    public string Reason { get; private set; } = null!;
    public string RequestKey { get; private set; } = null!;
    public DateTimeOffset BlockedAt { get; private set; }

    public static CourseVersionAccessBlock TakeDown(
        Guid id,
        CourseVersion version,
        Guid expectedRevision,
        Guid actorId,
        string requestKey,
        string? reason,
        DateTimeOffset now
    )
    {
        if (id == Guid.Empty || actorId == Guid.Empty)
            throw new DomainException(
                "content.invalid_identity",
                "A block and actor identity are required."
            );
        if (
            requestKey is not { Length: > 0 and <= 64 }
            || requestKey != requestKey.Trim()
        )
            throw new DomainException(
                "content.invalid_takedown",
                "A normalized request key is required."
            );
        if (version.Status != PublicationStatus.Published)
            throw new DomainException(
                "content.version_not_published",
                "Only a published version can be taken down."
            );
        if (version.Revision != expectedRevision)
            throw new DomainException(
                "content.stale_revision",
                "Refresh the version and retry."
            );
        return new CourseVersionAccessBlock
        {
            Id = id,
            CourseVersionId = version.Id,
            VersionRevision = expectedRevision,
            ActorId = actorId,
            Kind = ContentAccessBlockKind.EmergencyTakedown,
            Reason = NormalizeReason(reason),
            RequestKey = requestKey,
            BlockedAt = now.ToUniversalTime(),
        };
    }

    public bool IsReplay(
        Guid actorId,
        Guid revision,
        string requestKey,
        string reason
    ) =>
        ActorId == actorId
        && VersionRevision == revision
        && RequestKey == requestKey
        && Reason == reason;

    public static string NormalizeReason(string? reason)
    {
        var value = reason?.Trim();
        if (value is not { Length: > 0 and <= 1000 })
            throw new DomainException(
                "content.invalid_takedown_reason",
                "A reason of 1 to 1,000 characters is required."
            );
        return value;
    }
}
