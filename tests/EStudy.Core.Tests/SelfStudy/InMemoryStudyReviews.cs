using EStudy.Application.Retention;
using EStudy.Application.SelfStudy;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Core.Tests.SelfStudy;

internal sealed class InMemoryStudyReviews
    : IStudyReviewCardSource,
        IVocabularyReviewStore,
        IVocabularyReviewPersistence
{
    internal LearnerVocabulary? Card { get; set; }
    internal int Writes { get; private set; }
    internal string? RequestKey { get; private set; }
    internal ReviewResult? Result { get; private set; }

    public Task<LearnerVocabulary?> FindSavedAsync(
        Guid learnerId,
        string itemId,
        CancellationToken ct
    ) => Task.FromResult(Card);

    public Task<ReviewTarget?> FindOwnedAsync(
        Guid userId,
        Guid id,
        CancellationToken ct
    ) =>
        Task.FromResult<ReviewTarget?>(
            Card is null
                ? null
                : new(
                    Card.Id,
                    Card.Revision,
                    new(Card.Stage, Card.DueAt),
                    Card.IsSuspended
                )
        );

    public Task<RecordedReview?> FindRecordedAsync(
        Guid userId,
        Guid id,
        string requestKey,
        CancellationToken ct
    ) => Task.FromResult<RecordedReview?>(null);

    public Task<LearnerVocabulary?> FindForUpdateAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Card is { } card
            && card.UserId == userId
            && card.Id == id
            && card.Revision == expectedRevision
            && !card.IsSuspended
                ? card
                : null
        );

    public void AddLog(
        ReviewResult result,
        string requestKey,
        string payloadHash,
        Guid previousRevision
    )
    {
        Writes++;
        RequestKey = requestKey;
        Result = result;
    }

    public void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    ) { }

    public Task<bool> TrySaveAsync(CancellationToken ct) =>
        Task.FromResult(true);
}
