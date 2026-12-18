using EStudy.Application.Retention.Cards;
using EStudy.Domain.Retention.Cards;
using EStudy.Domain.Retention.Lexicon;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention.Cards;

internal sealed class FlashcardQueries(PlatformDbContext db) : IFlashcardQueries
{
    public Task<long?> FirstSenseAsync(long word, CancellationToken ct) =>
        db.Set<WordSense>()
            .Where(s => s.EntryId == word)
            .OrderBy(s => s.SenseNo)
            .Select(s => (long?)s.Id)
            .FirstOrDefaultAsync(ct);

    public Task<List<SavedCard>> SavedAsync(Guid owner, CancellationToken ct) =>
        (
            from link in db.Set<DeckCard>()
            join card in db.Set<ReviewCard>() on link.CardId equals card.Id
            join s in db.Set<WordSense>()
                on card.SenseId equals s.Id
                into senses
            from sense in senses.DefaultIfEmpty()
            join e in db.Set<DictionaryEntry>()
                on sense.EntryId equals e.Id
                into words
            from word in words.DefaultIfEmpty()
            where
                link.LearnerId == owner
                && card.LearnerId == owner
                && (card.SenseId == null || word.State == "Live")
            orderby card.DueAt, card.Id, link.DeckId
            select new SavedCard(
                card.Id,
                link.DeckId,
                (long?)word.Id,
                card.CustomEn ?? word.Headword,
                card.CustomVi ?? sense.MeaningVi,
                card.Stage,
                card.DueAt,
                card.IsPaused,
                !db.Set<DeckCard>()
                    .Any(other =>
                        other.CardId == card.Id && other.DeckId != link.DeckId
                    ),
                card.Stamp
            )
        ).ToListAsync(ct);
}
