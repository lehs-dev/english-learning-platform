using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

// Append-only state transition. Current state is the terminal event in the
// learner's chain; reinstatement preserves the previous exclusion evidence.
internal sealed class LeaderboardModerationEvent
{
    private LeaderboardModerationEvent() { }

    internal LeaderboardModerationEvent(LeaderboardModerationState state)
    {
        Id = state.Id;
        LearnerId = state.LearnerId;
        ActorId = state.ActorId;
        RequestId = state.RequestId;
        Reason = state.Reason;
        Excluded = state.Excluded;
        PreviousEventId = state.PreviousEventId;
        OccurredAt = state.OccurredAt;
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
