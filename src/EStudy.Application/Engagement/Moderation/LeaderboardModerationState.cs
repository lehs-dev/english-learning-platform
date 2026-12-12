using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record LeaderboardModerationState(
    Guid Id,
    Guid LearnerId,
    Guid ActorId,
    Guid RequestId,
    string Reason,
    bool Excluded,
    Guid? PreviousEventId,
    DateTimeOffset OccurredAt
)
{
    public static LeaderboardModerationState Create(
        Guid learnerId,
        Guid actorId,
        Guid requestId,
        string reason,
        bool excluded,
        Guid? previousEventId,
        DateTimeOffset at
    ) =>
        new(
            Guid.NewGuid(),
            learnerId,
            actorId,
            requestId,
            ModerationReason.Require(actorId, requestId, reason),
            excluded,
            previousEventId,
            at.ToUniversalTime()
        );
}
