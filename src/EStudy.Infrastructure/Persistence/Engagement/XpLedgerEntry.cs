using EStudy.Application.Engagement;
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

    internal XpLedgerEntry(XpReversalWrite write)
    {
        Id = write.Id;
        LearnerId = write.LearnerId;
        SourceKey = write.Reversal.SourceKey;
        Kind = XpGrantKind.Reversal;
        Delta = write.Reversal.Delta;
        OccurredAt = write.OccurredAt;
        OriginalGrantId = write.Reversal.OriginalId;
        OriginalGrantDelta = write.OriginalDelta;
        ModeratedBy = write.Reversal.ActorId;
        ModerationRequestId = write.Reversal.RequestId;
        ModerationReason = write.Reversal.Reason;
        RecordedAt = write.RecordedAt;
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
