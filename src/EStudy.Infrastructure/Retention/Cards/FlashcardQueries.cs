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
        db
            .Database.SqlQuery<SavedCard>(
                $"""
                SELECT c.Id,d.DeckId,d.WordId,COALESCE(c.CustomEn,e.Headword) AS English,COALESCE(c.CustomVi,m.Definitions) AS Vietnamese,
                c.Stage,c.DueAt,c.IsPaused,CONVERT(bit,IIF(d.WordId IS NULL OR COUNT(*) OVER(PARTITION BY d.WordId)=1,1,0)) AS IsLastCopy,c.Stamp
                FROM study.DeckCards d JOIN study.Cards c ON c.Id=d.CardId
                LEFT JOIN lex.Entries e ON e.Id=d.WordId
                OUTER APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),s.MeaningVi),N' • ') WITHIN GROUP (ORDER BY s.SenseNo) AS Definitions FROM lex.Senses s WHERE s.EntryId=d.WordId) m
                WHERE c.LearnerId={owner} AND d.LearnerId={owner} AND (d.WordId IS NULL OR e.State='Live')
                ORDER BY c.DueAt,c.Id
                """
            )
            .ToListAsync(ct);
}
