using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

internal sealed class XpLedgerEntry
{
    private XpLedgerEntry() { }

    public XpLedgerEntry(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    )
    {
        Id = Guid.NewGuid();
        LearnerId = learnerId;
        SourceKey = grant.SourceKey;
        Kind = grant.Kind;
        Delta = grant.Delta;
        OccurredAt = at.ToUniversalTime();
        switch (grant.Kind)
        {
            case XpGrantKind.SelfStudyCompleted or XpGrantKind.SelfStudyReview:
                AcademicSessionId = sourceId;
                break;
            case XpGrantKind.DueReview:
                ReviewLogId = sourceId;
                break;
            case XpGrantKind.DailyGoal:
                StudyDayId = sourceId;
                break;
            case XpGrantKind.LessonCompleted
            or XpGrantKind.LessonPerfect
            or XpGrantKind.SectionCompleted:
                SessionId = sourceId;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(grant));
        }
    }

    internal static XpLedgerEntry Reverse(
        XpLedgerEntry original,
        Guid actorId,
        Guid requestId,
        string reason,
        DateTimeOffset at
    )
    {
        var reversal = XpReversal.Create(
            original.Id,
            original.Kind,
            original.Delta,
            actorId,
            requestId,
            reason
        );
        if (at < original.OccurredAt)
            throw new InvalidOperationException(
                "Reversal cannot precede the grant."
            );
        return new XpLedgerEntry
        {
            Id = Guid.NewGuid(),
            LearnerId = original.LearnerId,
            SourceKey = reversal.SourceKey,
            Kind = XpGrantKind.Reversal,
            Delta = reversal.Delta,
            OccurredAt = original.OccurredAt,
            OriginalGrantId = original.Id,
            OriginalGrantDelta = original.Delta,
            ModeratedBy = reversal.ActorId,
            ModerationRequestId = reversal.RequestId,
            ModerationReason = reversal.Reason,
            RecordedAt = at.ToUniversalTime(),
        };
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public string SourceKey { get; private set; } = null!;
    public XpGrantKind Kind { get; private set; }
    public int Delta { get; private set; }
    public Guid? SessionId { get; private set; }
    public Guid? AcademicSessionId { get; private set; }
    public Guid? ReviewLogId { get; private set; }
    public Guid? StudyDayId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid? OriginalGrantId { get; private set; }
    public int? OriginalGrantDelta { get; private set; }
    public Guid? ModeratedBy { get; private set; }
    public Guid? ModerationRequestId { get; private set; }
    public string? ModerationReason { get; private set; }
    public DateTimeOffset? RecordedAt { get; private set; }
}
