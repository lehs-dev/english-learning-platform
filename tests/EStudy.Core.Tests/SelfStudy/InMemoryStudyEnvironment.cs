using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;

namespace EStudy.Core.Tests.SelfStudy;

internal sealed class InMemoryStudyEnvironment(StudyActivityDefinition activity)
    : IStudySessionStore,
        IStudyActivitySource,
        IStudyCompletionRewards,
        IStudyVocabularyReviews,
        IStudySessionTransactions
{
    private Dictionary<
        (Guid Learner, Guid Session),
        SelfStudySessionSnapshot
    > sessions = [];
    internal int Count => sessions.Count;
    internal int CommittedTransactions { get; private set; }
    internal int ActivityReads { get; private set; }
    internal int RewardGrants { get; private set; }
    internal bool FailSave { get; set; }

    public Task<SelfStudySession?> FindOwnedAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            sessions.TryGetValue((learnerId, sessionId), out var snapshot)
                ? SelfStudySession.Restore(snapshot)
                : null
        );

    public Task<SelfStudySession?> FindInProgressAsync(
        Guid learnerId,
        string activityId,
        string mode,
        string intent,
        CancellationToken ct
    )
    {
        var row = sessions
            .Where(pair => pair.Key.Learner == learnerId)
            .Select(pair => pair.Value)
            .FirstOrDefault(snapshot =>
                snapshot.Status == "InProgress"
                && snapshot.Activity.Id == activityId
                && snapshot.Activity.Mode == mode
                && snapshot.Intent == intent
            );
        return Task.FromResult(
            row is null ? null : SelfStudySession.Restore(row)
        );
    }

    public Task InsertAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        sessions.Add((learnerId, session.Id), session.Capture());
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (FailSave)
            throw new IOException("Injected persistence failure.");
        sessions[(learnerId, session.Id)] = session.Capture();
        return Task.CompletedTask;
    }

    public Task RequireReadyLearnerAsync(
        Guid learnerId,
        CancellationToken ct
    ) => Task.CompletedTask;

    public Task<StudyActivityDefinition> ResolveAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        ActivityReads++;
        return Task.FromResult(activity);
    }

    public Task<int> GrantAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        RewardGrants++;
        return Task.FromResult(10);
    }

    public Task<int> RecordAsync(
        Guid learnerId,
        Guid sessionId,
        string itemId,
        RecallRating rating,
        DateTimeOffset now,
        CancellationToken ct
    ) => Task.FromResult(3);

    public Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var before = new Dictionary<(Guid, Guid), SelfStudySessionSnapshot>(
            sessions
        );
        var rewardsBefore = RewardGrants;
        return Task.FromResult<IApplicationTransaction>(
            new TestApplicationTransaction(
                () => CommittedTransactions++,
                () =>
                {
                    sessions = before;
                    RewardGrants = rewardsBefore;
                }
            )
        );
    }
}
