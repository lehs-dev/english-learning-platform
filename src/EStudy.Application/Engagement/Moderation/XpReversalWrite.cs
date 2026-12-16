using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record XpReversalWrite(
    Guid Id,
    Guid LearnerId,
    XpReversal Reversal,
    int OriginalDelta,
    DateTimeOffset OccurredAt,
    DateTimeOffset RecordedAt
)
{
    public static XpReversalWrite Create(
        XpModerationEntry original,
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
        return new(
            Guid.NewGuid(),
            original.LearnerId,
            reversal,
            original.Delta,
            original.OccurredAt,
            at.ToUniversalTime()
        );
    }
}
