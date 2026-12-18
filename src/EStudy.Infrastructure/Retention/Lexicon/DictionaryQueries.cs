using EStudy.Application.Retention.Lexicon;
using EStudy.Domain.Retention.Lexicon;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention.Lexicon;

internal sealed class DictionaryQueries(PlatformDbContext db)
    : IDictionaryQueries
{
    public Task<List<Lexeme>> WordsAsync(
        string term,
        bool vietnamese,
        byte? level,
        string? part,
        long? affix,
        string? family,
        CancellationToken ct
    ) =>
        (
            from e in db.Set<DictionaryEntry>().AsNoTracking()
            join s in db.Set<WordSense>().AsNoTracking()
                on e.Id equals s.EntryId
            where
                e.State == "Live"
                && (
                    vietnamese
                        ? s.MeaningVi.Contains(term)
                        : e.Headword.Contains(term)
                )
                && (level == null || s.Cefr == level)
                && (part == null || part == e.PartOfSpeech)
                && (family == null || family == e.FamilyKey)
                && (
                    affix == null
                    || db.Set<EntryAffix>()
                        .Any(x => x.EntryId == e.Id && x.AffixId == affix)
                )
            orderby e.Headword == term descending, e.Headword, e.Id, s.SenseNo
            select new Lexeme(e, s)
        ).ToListAsync(ct);

    public Task<List<Affix>> AffixesAsync(CancellationToken ct) =>
        db.Set<Affix>()
            .AsNoTracking()
            .OrderBy(x => x.Form)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);
}
