using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Retention;
using EStudy.Domain.Retention.Cards;

namespace EStudy.Application.Retention.Cards;

public sealed class CardService(
    IPlatformSession session,
    ICardStore store,
    IStudyAwards awards,
    TimeProvider clock,
    bool platformV2 = false,
    EStudy.Application.Learning.Knowledge.LearningRecord? record = null
)
{
    public async Task<Deck> CreateDeckAsync(
        Guid learnerId,
        string title,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var deck = Deck.Create(learnerId, title, clock.GetUtcNow().UtcDateTime);
        store.Add(deck);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return deck;
    }

    public async Task<IReadOnlyList<Deck>> DecksAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var decks = await store.DecksAsync(learnerId, ct);
        await tx.CommitAsync(ct);
        return decks;
    }

    public async Task<IReadOnlyList<ReviewCardProjection>> CardsAsync(
        Guid learnerId,
        long? deckId,
        bool dueOnly,
        int take,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        if (deckId is long id)
            await RequireDeckAsync(learnerId, id, ct);
        var cards = await store.CardsAsync(
            learnerId,
            deckId,
            dueOnly ? clock.GetUtcNow().UtcDateTime : null,
            Math.Clamp(take, 1, 200),
            ct
        );
        await tx.CommitAsync(ct);
        return cards;
    }

    public Task<ReviewCard> AddSenseAsync(
        Guid learnerId,
        long deckId,
        long senseId,
        CancellationToken ct
    ) =>
        AddAsync(
            learnerId,
            deckId,
            senseId,
            utc => ReviewCard.ForSense(learnerId, senseId, utc),
            ct
        );

    public Task<ReviewCard> AddCustomAsync(
        Guid learnerId,
        long deckId,
        string english,
        string vietnamese,
        CancellationToken ct
    ) =>
        AddAsync(
            learnerId,
            deckId,
            null,
            utc => ReviewCard.Custom(learnerId, english, vietnamese, utc),
            ct
        );

    private async Task<ReviewCard> AddAsync(
        Guid learnerId,
        long deckId,
        long? senseId,
        Func<DateTime, ReviewCard> create,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var deck = await RequireDeckAsync(learnerId, deckId, ct);
        await RequireSenseAsync(senseId, ct);
        var utc = clock.GetUtcNow().UtcDateTime;
        var card =
            !platformV2 && senseId is long id
                ? await store.ForSenseAsync(learnerId, id, ct)
                : null;
        if (card is null)
        {
            card = create(utc);
            store.Add(card);
            await session.SaveAsync(ct);
        }
        await LinkAsync(deck, card, utc, ct);
        await tx.CommitAsync(ct);
        return card;
    }

    public async Task SetMembershipAsync(
        Guid learnerId,
        long deckId,
        long cardId,
        bool include,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var deck = await RequireDeckAsync(learnerId, deckId, ct);
        var card = await RequireCardAsync(learnerId, cardId, ct);
        if (include)
        {
            await RequireSenseAsync(card.SenseId, ct);
            await LinkAsync(deck, card, clock.GetUtcNow().UtcDateTime, ct);
        }
        else if (
            await store.LinkAsync(learnerId, deckId, cardId, ct) is { } link
        )
        {
            store.Remove(link);
            await session.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private async Task LinkAsync(
        Deck deck,
        ReviewCard card,
        DateTime utc,
        CancellationToken ct
    )
    {
        if (
            await store.LinkAsync(deck.LearnerId, deck.Id, card.Id, ct)
            is not null
        )
            return;
        store.Add(DeckCard.Link(deck, card, utc));
        await session.SaveAsync(ct);
    }

    public async Task<ReviewCard> SetPausedAsync(
        Guid learnerId,
        long cardId,
        bool paused,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var card = await RequireCardAsync(learnerId, cardId, ct);
        RequireStamp(card, stamp);
        card.SetPaused(paused);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return card;
    }

    public Task<CardReviewResult> ReviewAsync(
        Guid learnerId,
        long cardId,
        Guid requestId,
        RecallRating rating,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ReceiptRetry.RunAsync(
            session,
            () =>
                ReviewOnceAsync(
                    learnerId,
                    cardId,
                    requestId,
                    rating,
                    stamp,
                    ct
                ),
            ct
        );

    private async Task<CardReviewResult> ReviewOnceAsync(
        Guid learnerId,
        long cardId,
        Guid requestId,
        RecallRating rating,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireOwnerAsync(learnerId, ct);
        var card = await RequireCardAsync(learnerId, cardId, ct);
        // Return the committed schedule even if another review changed the card later.
        var receipt = await store.ReceiptAsync(cardId, requestId, ct);
        if (receipt is not null)
        {
            if (receipt.Review.Rating != rating.ToString())
                throw new UseCaseException(
                    409,
                    "review.conflicting_request",
                    "The original review used another rating."
                );
            await tx.CommitAsync(ct);
            return receipt;
        }
        RequireStamp(card, stamp);
        await RequireSenseAsync(card.SenseId, ct);
        if (requestId == Guid.Empty)
            throw new UseCaseException(
                400,
                "review.invalid_identity",
                "Specify a request ID."
            );
        var utc = clock.GetUtcNow().UtcDateTime;
        var change = card.Review(rating, utc);
        var review = CardReview.Record(
            cardId,
            requestId,
            platformV2
                ? change with
                {
                    PolicyVersion = "v2:" + change.PolicyVersion,
                }
                : change
        );
        store.Add(review);
        await session.SaveAsync(ct);
        var points =
            platformV2 && change.WasDue || change.DueXpEligible
                ? await awards.AwardReviewAsync(learnerId, review.Id, utc, ct)
                : 0;
        await session.SaveAsync(ct);
        if (platformV2 && record != null)
            await record.ReviewedAsync(
                learnerId,
                review.Id,
                rating.ToString(),
                utc,
                ct
            );
        await tx.CommitAsync(ct);
        return new CardReviewResult(review, points);
    }

    private async Task RequireOwnerAsync(Guid learnerId, CancellationToken ct)
    {
        await session.LockAsync($"learner:{learnerId:D}", ct);
        await session.RequireAsync(learnerId, "study.learn", ct);
        if (!await store.IsLearnerAsync(learnerId, ct))
            throw new UseCaseException(
                403,
                "cards.learner_required",
                "Complete onboarding before using cards."
            );
    }

    private async Task RequireSenseAsync(long? senseId, CancellationToken ct)
    {
        if (senseId is long id && !await store.IsPublishedAsync(id, ct))
            throw new UseCaseException(
                404,
                "cards.sense_unavailable",
                "Dictionary meaning unavailable."
            );
    }

    private async Task<Deck> RequireDeckAsync(
        Guid learnerId,
        long deckId,
        CancellationToken ct
    ) =>
        await store.DeckAsync(learnerId, deckId, ct)
        ?? throw new UseCaseException(
            404,
            "cards.deck_not_found",
            "Deck not found."
        );

    private async Task<ReviewCard> RequireCardAsync(
        Guid learnerId,
        long cardId,
        CancellationToken ct
    ) =>
        await store.CardAsync(learnerId, cardId, ct)
        ?? throw new UseCaseException(
            404,
            "cards.not_found",
            "Card not found."
        );

    private static void RequireStamp(ReviewCard card, byte[] stamp)
    {
        if (!card.Stamp.AsSpan().SequenceEqual(stamp))
            throw new UseCaseException(
                409,
                "review.stale_card",
                "The card changed. Reload and try again."
            );
    }
}
