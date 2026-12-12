using EStudy.Application.Retention;
using EStudy.Core.Tests.Engagement;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Core.Tests.Retention;

internal sealed class InMemoryVocabularyReviewCommit(InMemoryStudyDays days)
    : IVocabularyReviewPersistence
{
    internal LearnerVocabulary? Card;
    internal bool SaveSucceeds = true;
    internal Exception? SaveError;
    internal readonly List<(
        ReviewResult Result,
        string Key,
        string Hash,
        Guid PreviousRevision
    )> Logs = [];
    internal int Saves;
    internal VocabularyReviewCommitService Service =>
        new(this, days.Service, days);

    internal LearnerVocabulary AddCard(DateTimeOffset? dueAt = null)
    {
        var entry = VocabularyEntry.Create(
            Guid.NewGuid(),
            "en",
            "word",
            "word",
            "meaning",
            "source",
            "source",
            "source",
            "source",
            Guid.NewGuid()
        );
        Card = LearnerVocabulary.Add(
            Guid.NewGuid(),
            days.LearnerId,
            entry,
            Guid.NewGuid(),
            dueAt ?? InMemoryStudyDays.Now.AddDays(-1)
        );
        return Card;
    }

    internal static ReviewResult Result(
        LearnerVocabulary card,
        RecallRating rating = RecallRating.Good
    )
    {
        var transition = new ReviewSchedule(card.Stage, card.DueAt).Review(
            rating,
            InMemoryStudyDays.Now
        );
        return new(
            Guid.NewGuid(),
            card.Id,
            rating.ToString(),
            transition.WasDue,
            transition.PolicyVersion,
            transition.Previous.Stage,
            transition.Previous.DueAt,
            transition.Next.Stage,
            transition.Next.DueAt,
            transition.ReviewedAt,
            transition.DueXpEligible,
            Guid.NewGuid()
        );
    }

    public Task<LearnerVocabulary?> FindForUpdateAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        CancellationToken ct
    )
    {
        days.Events.Add("vocabulary:find");
        return Task.FromResult(
            Card is { } card
            && card.UserId == userId
            && card.Id == id
            && card.Revision == expectedRevision
            && !card.IsSuspended
                ? card
                : null
        );
    }

    public void AddLog(
        ReviewResult result,
        string requestKey,
        string payloadHash,
        Guid previousRevision
    )
    {
        days.Events.Add("review:log");
        Logs.Add((result, requestKey, payloadHash, previousRevision));
    }

    public void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    ) => days.AddGrant(learnerId, grant, sourceId, at);

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        days.Events.Add("save:vocabulary");
        Saves++;
        if (SaveError is { } error)
            throw error;
        if (!SaveSucceeds)
        {
            days.Events.Add("tracking:clear");
            Logs.Clear();
            return false;
        }
        await days.SaveAsync(ct);
        return true;
    }
}
