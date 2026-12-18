using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

public sealed record XpReversal
{
    private XpReversal(
        Guid originalId,
        int delta,
        Guid actorId,
        Guid requestId,
        string reason
    )
    {
        OriginalId = originalId;
        Delta = delta;
        ActorId = actorId;
        RequestId = requestId;
        Reason = reason;
    }

    public Guid OriginalId { get; }
    public int Delta { get; }
    public Guid ActorId { get; }
    public Guid RequestId { get; }
    public string Reason { get; }
    public string SourceKey => $"xp-reversal:{OriginalId:D}";

    public static XpReversal Create(
        Guid originalId,
        XpGrantKind kind,
        int originalDelta,
        Guid actorId,
        Guid requestId,
        string? reason
    )
    {
        var expected = kind switch
        {
            XpGrantKind.LessonCompleted => XpPoints.Lesson,
            XpGrantKind.LessonPerfect => XpPoints.Perfect,
            XpGrantKind.DueReview or XpGrantKind.SelfStudyReview =>
                XpPoints.DueReview,
            XpGrantKind.SelfStudyCompleted => XpPoints.Lesson,
            XpGrantKind.DailyGoal => DailyXpPolicy.Points,
            XpGrantKind.SectionCompleted => XpPoints.Section,
            _ => 0,
        };
        if (
            originalId == Guid.Empty
            || expected == 0
            || originalDelta != expected
        )
            throw new DomainException(
                "engagement.invalid_original_grant",
                "An original positive grant is required."
            );
        return new(
            originalId,
            -originalDelta,
            actorId,
            requestId,
            ModerationReason.Require(actorId, requestId, reason)
        );
    }
}
