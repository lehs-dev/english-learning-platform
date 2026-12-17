using EStudy.Application.Retention.Lexicon;
using EStudy.Domain.Retention.Lexicon;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention.Lexicon;

internal sealed class LexiconStore(PlatformDbContext db) : ILexiconStore
{
    public Task<DictionaryEntry?> EntryAsync(long id, CancellationToken ct) =>
        db.Set<DictionaryEntry>().SingleOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> HasSenseAsync(long entryId, CancellationToken ct) =>
        db.Set<WordSense>().AnyAsync(s => s.EntryId == entryId, ct);

    public Task<bool> ContainsSenseAsync(
        long entryId,
        long senseId,
        CancellationToken ct
    ) =>
        db.Set<WordSense>()
            .AnyAsync(s => s.EntryId == entryId && s.Id == senseId, ct);

    public Task<bool> ReadyAudioAsync(long id, CancellationToken ct) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT Id AS [Value] FROM catalog.vReadyAudio WITH (HOLDLOCK) WHERE Id={id}"
            )
            .AnyAsync(ct);

    public async Task<IReadOnlyList<DictionaryWord>> LookupAsync(
        string headword,
        CancellationToken ct
    )
    {
        var entries = await db.Set<DictionaryEntry>()
            .AsNoTracking()
            .Where(e => e.Headword == headword && e.State == "Live")
            .OrderBy(e => e.PartOfSpeech)
            .ThenBy(e => e.Variant)
            .ToListAsync(ct);
        var ids = entries.Select(e => e.Id).ToArray();
        if (ids.Length == 0)
            return [];
        var senses = await db.Set<WordSense>()
            .AsNoTracking()
            .Where(s => ids.Contains(s.EntryId))
            .OrderBy(s => s.SenseNo)
            .ToListAsync(ct);
        var usages = await (
            from u in db.Set<WordUsage>().AsNoTracking()
            join s in db.Set<WordSense>() on u.SenseId equals s.Id
            where ids.Contains(s.EntryId)
            orderby s.SenseNo, u.SortNo
            select new { s.EntryId, Usage = u }
        ).ToListAsync(ct);
        var affixes = await (
            from link in db.Set<EntryAffix>()
            join a in db.Set<Affix>().AsNoTracking() on link.AffixId equals a.Id
            where ids.Contains(link.EntryId)
            orderby link.SortNo
            select new { link.EntryId, Affix = a }
        ).ToListAsync(ct);
        var audio = await db
            .Database.SqlQuery<long>(
                $"""
                SELECT a.Id AS [Value] FROM catalog.vReadyAudio a JOIN lex.Entries e ON a.Id IN (e.AudioUkId,e.AudioUsId)
                WHERE e.Headword={headword} AND e.State='Live'
                """
            )
            .ToHashSetAsync(ct);
        long? Ready(long? id) =>
            id.HasValue && audio.Contains(id.Value) ? id : null;
        return entries
            .Select(e => new DictionaryWord(
                e.Id,
                e.Headword,
                e.PartOfSpeech,
                e.Variant,
                e.FamilyKey,
                e.BaseEntryId,
                e.PastSimple,
                e.PastParticiple,
                e.IpaUk,
                e.IpaUs,
                Ready(e.AudioUkId),
                Ready(e.AudioUsId),
                senses.Where(s => s.EntryId == e.Id).ToArray(),
                usages
                    .Where(u => u.EntryId == e.Id)
                    .Select(u => u.Usage)
                    .ToArray(),
                affixes
                    .Where(a => a.EntryId == e.Id)
                    .Select(a => a.Affix)
                    .ToArray()
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<SoundProjection>> SoundsAsync(
        string accent,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<SoundProjection>(
                $"""
                SELECT s.Id,s.Accent,s.Symbol,s.Category,s.GridRow,s.GridCol,s.GuideVi,a.Id AS AudioId,s.ExampleSenseId
                FROM lex.Sounds s LEFT JOIN catalog.vReadyAudio a ON a.Id=s.AudioId
                WHERE s.Accent={accent} ORDER BY s.GridRow,s.GridCol
                """
            )
            .ToListAsync(ct);

    public Task<string?> AudioLocationAsync(
        long assetId,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<string>(
                $"""
                SELECT a.Location AS [Value] FROM catalog.vReadyAudio a WITH (HOLDLOCK) WHERE a.Id={assetId}
                AND (EXISTS (SELECT 1 FROM lex.Entries e WHERE e.State='Live' AND a.Id IN (e.AudioUkId,e.AudioUsId))
                OR EXISTS (SELECT 1 FROM lex.Sounds s WHERE s.AudioId=a.Id))
                """
            )
            .SingleOrDefaultAsync(ct);

    public void Add(DictionaryEntry entry) => db.Add(entry);

    public void Add(WordSense sense) => db.Add(sense);

    public void Add(WordUsage usage) => db.Add(usage);

    public void Add(Affix affix) => db.Add(affix);

    public void Add(EntryAffix link) => db.Add(link);

    public void Add(SpeechSound sound) => db.Add(sound);
}
