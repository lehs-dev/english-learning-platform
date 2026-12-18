using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Retention.Lexicon;

namespace EStudy.Application.Catalog;

public sealed class VocabularyPublisher(
    IVocabularyQueries rows,
    IPlatformSession session,
    ILexiconStore words,
    ICatalogStore catalog,
    TimeProvider clock,
    ILearningPathStore paths
)
{
    public async Task<long> ImportAsync(
        string collection,
        Stream file,
        CancellationToken ct
    )
    {
        var lines = rows.Parse(file)
            .Select(x =>
                x with
                {
                    Part = x.Part.ToLowerInvariant() switch
                    {
                        "n." or "noun." => "noun",
                        "v." => "verb",
                        "adj." => "adjective",
                        "adv." => "adverb",
                        "pron." => "pronoun",
                        "prep." => "preposition",
                        "det." => "determiner",
                        "conj." => "conjunction",
                        "exclam." => "exclamation",
                        "modal v." => "modal verb",
                        "auxiliary v." => "auxiliary verb",
                        _ => x.Part,
                    },
                }
            )
            .ToList();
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
        await session.LockAsync("catalog:vocabulary", ct);
        return await rows.InsertAsync(collection, lines, ct);
    }

    // A dictionary publication and its source link share the HTTP command transaction.
    // The row is still Pending until the editor separately approves a topic mapping.
    public async Task<(long WordId, long SenseId)> PublishEntryAsync(
        Guid actor,
        long batch,
        long row,
        byte[] stamp,
        LexiconService lexicon,
        CancellationToken ct
    )
    {
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        await session.RequireAsync(actor, "selfstudy.publish", ct);
        await session.LockAsync("catalog:vocabulary", ct);
        var item = await rows.RowAsync(batch, row, ct) ?? throw Invalid();
        PlatformConcurrency.Check(item.Stamp, stamp);
        if (
            item.WordId != null
            || item.State != "Pending"
            || item.Source == null
        )
            throw Invalid();
        var source = JsonSerializer.Deserialize<ImportLine>(item.Source)
            ?? throw Invalid();
        if (string.IsNullOrWhiteSpace(source.MeaningVi))
            throw Invalid();
        var entry = await lexicon.CreateEntryAsync(
            actor,
            item.Label,
            item.Part,
            1,
            ct
        );
        await lexicon.EditAsync(
            actor,
            entry.Id,
            entry.Stamp,
            new(
                null,
                null,
                null,
                null,
                $"{item.Collection} #{batch}/{row}",
                null,
                source.IpaUs,
                null,
                null
            ),
            ct
        );
        var level = (byte)(
            Array.IndexOf(
                new[] { "A1", "A2", "B1", "B2", "C1", "C2" },
                item.Level
            ) + 1
        );
        var sense = await lexicon.AddSenseAsync(
            actor,
            entry.Id,
            1,
            level,
            source.MeaningVi,
            ct
        );
        if (!string.IsNullOrWhiteSpace(source.ExampleEn))
            await lexicon.AddUsageAsync(
                actor,
                entry.Id,
                sense.Id,
                "Example",
                source.ExampleEn,
                source.ExampleVi,
                1,
                null,
                ct
            );
        await lexicon.PublishAsync(actor, entry.Id, entry.Stamp, ct);
        await rows.MatchAsync(row, entry.Id, stamp, ct);
        return (entry.Id, sense.Id);
    }

    public async Task<VocabularyReview> ReviewAsync(
        long batch,
        string term,
        string level,
        CancellationToken ct
    )
    {
        var all = await rows.LoadAsync(batch, ct);
        if (all.Count == 0)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Unknown import."
            );
        var matches = await rows.MatchesAsync(batch, ct);
        return new VocabularyReview(all, matches, term.Trim(), level);
    }

    public async Task<(int Approved, int Created)> ApproveReadyAsync(
        Guid actor,
        long batch,
        long topic,
        string term,
        string level,
        byte[] expectedStamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        await session.RequireAsync(actor, "selfstudy.publish", ct);
        await session.LockAsync("catalog:vocabulary", ct);
        if (await catalog.TopicAsync(topic, ct) == null)
            throw Invalid();
        var preview = await ReviewAsync(batch, term, level, ct);
        PlatformConcurrency.Check(preview.Stamp, expectedStamp);
        if (preview.Ready.Length == 0)
            throw Invalid();
        var created = preview.Ready.Count(x => x.WordId == null);
        await rows.InsertApprovedAsync(actor, batch, topic, preview.Ready, ct);
        session.Audit(
            actor,
            "vocabulary.approve_batch",
            "VocabularyImport",
            batch.ToString(),
            $"topic={topic}, approved={preview.Ready.Length}, created={created}",
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return (preview.Ready.Length, created);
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
        var old = await rows.RowAsync(batch, row, ct) ?? throw Invalid();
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
        return await rows.RowAsync(batch, row, ct) ?? throw Invalid();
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
