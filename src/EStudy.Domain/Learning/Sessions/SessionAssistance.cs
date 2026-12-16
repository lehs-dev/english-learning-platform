namespace EStudy.Domain.Learning;

// One accepted use of each kind per snapshotted exercise. Retry returns this receipt.
public sealed class SessionAssistance
{
    private SessionAssistance() { }

    internal SessionAssistance(
        Guid sessionId,
        Guid exerciseId,
        Guid blockId,
        AssistanceKind kind,
        string requestKey,
        Guid expectedRevision,
        Guid resultRevision,
        DateTimeOffset occurredAt
    )
    {
        SessionId = sessionId;
        ExerciseId = exerciseId;
        BlockId = blockId;
        Kind = kind;
        RequestKey = requestKey;
        ExpectedRevision = expectedRevision;
        ResultRevision = resultRevision;
        OccurredAt = occurredAt;
    }

    public Guid SessionId { get; private set; }
    public Guid ExerciseId { get; private set; }
    public Guid BlockId { get; private set; }
    public AssistanceKind Kind { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public Guid ExpectedRevision { get; private set; }
    public Guid ResultRevision { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
