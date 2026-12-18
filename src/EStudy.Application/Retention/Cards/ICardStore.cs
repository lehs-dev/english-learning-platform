using EStudy.Domain.Retention.Cards;

namespace EStudy.Application.Retention.Cards;

public interface ICardStore
{
    Task<bool> IsLearnerAsync(Guid learnerId, CancellationToken ct);
    Task<bool> IsPublishedAsync(long senseId, CancellationToken ct);
    Task<Deck?> DeckAsync(Guid learnerId, long deckId, CancellationToken ct);
    Task<ReviewCard?> CardAsync(
        Guid learnerId,
        long cardId,
        CancellationToken ct
    );
    Task<ReviewCard?> ForSenseAsync(
        Guid learnerId,
        long senseId,
        CancellationToken ct
    );
    Task<DeckCard?> LinkAsync(
        Guid learnerId,
        long deckId,
        long cardId,
        CancellationToken ct
    );
    Task<CardReviewResult?> ReceiptAsync(
        long cardId,
        Guid requestId,
        CancellationToken ct
    );
    Task<IReadOnlyList<Deck>> DecksAsync(Guid learnerId, CancellationToken ct);
    Task<IReadOnlyList<ReviewCardProjection>> CardsAsync(
        Guid learnerId,
        long? deckId,
        DateTime? dueBy,
        int take,
        CancellationToken ct
    );
    void Add(Deck deck);
    void Add(ReviewCard card);
    void Add(DeckCard link);
    void Add(CardReview review);
    void Remove(DeckCard link);
}
