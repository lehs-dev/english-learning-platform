using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

// Append-only state transition. Current state is the terminal event in the
// learner's chain; reinstatement preserves the previous exclusion evidence.
internal sealed class LeaderboardModerationEvent
{
    private LeaderboardModerationEvent() { }

    internal LeaderboardModerationEvent(
        Guid learnerId,
        Guid actorId,
        Guid requestId,
        string reason,
        bool excluded,
        Guid? previousEventId,
        DateTimeOffset at
    )
    {
        Id = Guid.NewGuid();
        LearnerId = learnerId;
        ActorId = actorId;
        RequestId = requestId;
        Reason = ModerationReason.Require(actorId, requestId, reason);
        Excluded = excluded;
        PreviousEventId = previousEventId;
        OccurredAt = at.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid ActorId { get; private set; }
    public Guid RequestId { get; private set; }
    public string Reason { get; private set; } = null!;
    public bool Excluded { get; private set; }
    public Guid? PreviousEventId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
