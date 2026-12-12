namespace EStudy.Infrastructure.Identity;

// Raw reason is restricted governance data, not a public/audit projection.
internal sealed class AccountSuspensionEvent
{
    private AccountSuspensionEvent() { }

    internal AccountSuspensionEvent(
        Guid userId,
        Guid actorId,
        bool suspended,
        string reason,
        Guid previousRevision,
        Guid revision,
        DateTimeOffset occurredAt
    )
    {
        Id = Guid.NewGuid();
        UserId = userId;
        ActorId = actorId;
        Suspended = suspended;
        Reason = reason.Trim();
        PreviousRevision = previousRevision;
        Revision = revision;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ActorId { get; private set; }
    public bool Suspended { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid PreviousRevision { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
