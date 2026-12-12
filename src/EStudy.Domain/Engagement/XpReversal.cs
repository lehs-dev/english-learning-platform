using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

public sealed record XpReversal
{
    private XpReversal(Guid originalId, int delta, Guid actorId, Guid requestId, string reason)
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

    public static XpReversal Create(Guid originalId, XpGrantKind kind, int originalDelta, Guid actorId, Guid requestId, string? reason)
    {
        var expected = kind switch
        {
            XpGrantKind.LessonCompleted => 20,
            XpGrantKind.LessonPerfect => 10,
            XpGrantKind.DueReview or XpGrantKind.SelfStudyReview => 2,
            XpGrantKind.SelfStudyCompleted => 20,
            XpGrantKind.DailyGoal => 15,
            XpGrantKind.SectionCompleted => 50,
            _ => 0
        };
        if (originalId == Guid.Empty || expected == 0 || originalDelta != expected)
            throw new DomainException("engagement.invalid_original_grant", "An original positive grant is required.");
        return new(originalId, -originalDelta, actorId, requestId, ModerationReason.Require(actorId, requestId, reason));
    }
}

public static class ModerationReason
{
    public static string Require(Guid actorId, Guid requestId, string? reason)
    {
        if (actorId == Guid.Empty || requestId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            throw new DomainException("engagement.invalid_moderation", "Actor, request identity and a reason of at most 1000 characters are required.");
        return reason.Trim();
    }
}
