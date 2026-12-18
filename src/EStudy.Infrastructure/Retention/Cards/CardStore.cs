using EStudy.Application.Retention.Cards;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Retention.Cards;
using EStudy.Domain.Retention.Lexicon;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention.Cards;

internal sealed class CardStore(PlatformDbContext db) : ICardStore
{
    public Task<bool> IsLearnerAsync(Guid learnerId, CancellationToken ct) =>
        db.Set<LearnerProfile>().AnyAsync(l => l.UserId == learnerId, ct);

    public Task<bool> IsPublishedAsync(long senseId, CancellationToken ct) =>
        (
            from s in db.Set<WordSense>()
            join e in db.Set<DictionaryEntry>() on s.EntryId equals e.Id
            where s.Id == senseId && e.State == "Live"
            select s.Id
        ).AnyAsync(ct);

    public Task<Deck?> DeckAsync(
        Guid learnerId,
        long deckId,
        CancellationToken ct
    ) =>
        db.Set<Deck>()
            .SingleOrDefaultAsync(
                d => d.Id == deckId && d.LearnerId == learnerId,
                ct
            );

    public Task<ReviewCard?> CardAsync(
        Guid learnerId,
        long cardId,
        CancellationToken ct
    ) =>
        db.Set<ReviewCard>()
            .SingleOrDefaultAsync(
                c => c.Id == cardId && c.LearnerId == learnerId,
                ct
            );

    public Task<ReviewCard?> ForSenseAsync(
        Guid learnerId,
        long senseId,
        CancellationToken ct
    ) =>
        db.Set<ReviewCard>()
            .SingleOrDefaultAsync(
                c => c.SenseId == senseId && c.LearnerId == learnerId,
                ct
            );

    public Task<DeckCard?> LinkAsync(
        Guid learnerId,
        long deckId,
        long cardId,
        CancellationToken ct
    ) =>
        db.Set<DeckCard>()
            .SingleOrDefaultAsync(
                l =>
                    l.DeckId == deckId
                    && l.CardId == cardId
                    && l.LearnerId == learnerId,
                ct
            );

    public Task<CardReviewResult?> ReceiptAsync(
        long cardId,
        Guid requestId,
        CancellationToken ct
    ) =>
        db.Set<CardReview>()
            .AsNoTracking()
            .Where(r => r.CardId == cardId && r.RequestId == requestId)
            .Select(r => new CardReviewResult(
                r,
                db.Set<XpAward>()
                    .Where(x => x.ReviewId == r.Id)
                    .Select(x => x.Points)
                    .FirstOrDefault()
            ))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Deck>> DecksAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        await db.Set<Deck>()
            .AsNoTracking()
            .Where(d => d.LearnerId == learnerId)
            .OrderBy(d => d.Title)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ReviewCardProjection>> CardsAsync(
        Guid learnerId,
        long? deckId,
        DateTime? dueBy,
        int take,
        CancellationToken ct
    )
    {
        var cards = db.Set<ReviewCard>().Where(c => c.LearnerId == learnerId);
        if (deckId is not null)
            cards = cards.Where(c =>
                db.Set<DeckCard>()
                    .Any(l =>
                        l.CardId == c.Id
                        && l.DeckId == deckId
                        && l.LearnerId == learnerId
                    )
            );
        if (dueBy is not null)
            cards = cards.Where(c => !c.IsPaused && c.DueAt <= dueBy);
        var query =
            from card in cards
            join sense in db.Set<WordSense>()
                on card.SenseId equals sense.Id
                into senses
            from sense in senses.DefaultIfEmpty()
            join entry in db.Set<DictionaryEntry>()
                on sense.EntryId equals entry.Id
                into entries
            from entry in entries.DefaultIfEmpty()
            where card.SenseId == null || entry.State == "Live"
            orderby card.DueAt, card.Id
            select new ReviewCardProjection(
                card.Id,
                card.SenseId,
                card.CustomEn ?? entry.Headword,
                card.CustomVi ?? sense.MeaningVi,
                card.Stage,
                card.DueAt,
                card.IsPaused,
                card.Stamp
            );
        return await query.Take(take).ToListAsync(ct);
    }

    public void Add(Deck deck) => db.Add(deck);

    public void Add(ReviewCard card) => db.Add(card);

    public void Add(DeckCard link) => db.Add(link);

    public void Add(CardReview review) => db.Add(review);

    public void Remove(DeckCard link) => db.Remove(link);
}
