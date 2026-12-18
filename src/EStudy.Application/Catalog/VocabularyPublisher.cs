using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Retention.Lexicon;

namespace EStudy.Application.Catalog;

public sealed class VocabularyPublisher(
    IVocabularyQueries rows,
    IPlatformSession session,
    ILexiconStore words,
    ICatalogStore catalog,
    ILearningPathStore paths
)
{
    public async Task<long> ImportAsync(
        string collection,
        Stream file,
        CancellationToken ct
    )
    {
        var lines = rows.Parse(file);
        if (
            collection is not ("Oxford3000" or "Oxford5000")
            || lines.Count is 0 or > 20000
            || lines.Any(x =>
                x.Label.Length > 300
                || x.Part.Length is 0 or > 80
                || x.Level is not ("A1" or "A2" or "B1" or "B2" or "C1" or "C2")
            )
        )
            throw Invalid();
        return await rows.InsertAsync(collection, lines, ct);
    }

    public async Task<ImportedWord> DecideAsync(
        long batch,
        long row,
        long? word,
        string? level,
        long[] topics,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await session.LockAsync("catalog:vocabulary", ct);
        var old = (await rows.LoadAsync(batch, ct)).SingleOrDefault(x =>
            x.Id == row
        ) ?? throw Invalid();
        PlatformConcurrency.Check(old.Stamp, stamp);
        if (word.HasValue)
        {
            var entry = await words.EntryAsync(word.Value, ct);
            if (
                entry?.State != "Live"
                || !string.Equals(
                    entry.PartOfSpeech,
                    old.Part,
                    StringComparison.OrdinalIgnoreCase
                )
                || topics.Length == 0
            )
                throw Invalid();
            foreach (var id in topics)
                if (await catalog.TopicAsync(id, ct) == null)
                    throw Invalid();
        }
        await rows.DecideAsync(
            row,
            word,
            level ?? old.Level,
            topics,
            stamp,
            ct
        );
        return (await rows.LoadAsync(batch, ct)).Single(x => x.Id == row);
    }

    public async Task ValidateAsync(
        long id,
        VocabularyLink[] links,
        bool save,
        CancellationToken ct
    )
    {
        if (links.Length == 0)
            throw Invalid();
        await session.LockAsync("catalog:vocabulary", ct);
        var approved = (await rows.LoadAsync(null, ct)).ToLookup(r =>
            (r.WordId, r.Level)
        );
        var linked = (await paths.ItemsAsync(id, ct))
            .Select(i => i.LessonId)
            .ToHashSet();
        foreach (var item in links)
        {
            if (
                !approved[(item.WordId, item.Level)]
                    .Any(r =>
                        item.Topics.All(
                            JsonSerializer
                                .Deserialize<long[]>(r.Topics)!
                                .Contains
                        )
                    ) || !item.Lessons.All(linked.Contains)
            )
                throw Invalid();
        }
        if (save)
            await rows.SaveAsync(id, links, ct);
    }

    private static UseCaseException Invalid() =>
        new(
            422,
            "validation.failed",
            "Check word, level, topic and lesson mappings."
        );
}
