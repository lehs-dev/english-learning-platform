using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Infrastructure.Retention.Library;

public sealed class VocabularyLibrary(StudyMaterialQueries materials)
    : IVocabularyWordSource
{
    private Task<VocabularyWord[]>? snapshot;

    public Task<VocabularyWord[]> WordsAsync(CancellationToken ct) =>
        snapshot ??= materials.WordsAsync(ct);

    internal static async Task<VocabularyWord[]> ReadOriginalWordsAsync(
        StudyDbContext db,
        EmbeddedStudyCatalog authored,
        CancellationToken ct
    )
    {
        var entries = await AuthoredVocabulary
            .Active(db, includeAcademic: true, includeArchived: true)
            .Where(entry =>
                entry.LanguageCode == "en"
                && entry.SenseKey != VocabularySourceMetadata.ManagedSenseKey
            )
            .OrderBy(entry => entry.NormalizedTerm)
            .ThenBy(entry => entry.SenseKey)
            .ThenBy(entry => entry.Id)
            .ToArrayAsync(ct);
        var memberships = await (
            from member in db.Set<VocabularyGroupEntryRow>().AsNoTracking()
            join wordGroup in db.Set<VocabularyGroupRow>().AsNoTracking()
                on member.GroupId equals wordGroup.Id
            join collection in db.Set<VocabularyCollectionRow>().AsNoTracking()
                on wordGroup.CollectionId equals collection.Id
            where collection.IsPublished
            select new { member.EntryId, wordGroup.Level }
        ).ToArrayAsync(ct);
        var levels = memberships.ToLookup(
            member => member.EntryId,
            member => member.Level
        );
        var result = new List<VocabularyWord>();
        foreach (
            var group in entries.GroupBy(
                entry => entry.NormalizedTerm,
                StringComparer.OrdinalIgnoreCase
            )
        )
        {
            var word = authored.WordsByTerm.GetValueOrDefault(group.Key);
            var original = group
                .Where(entry =>
                    entry.Source != VocabularySourceMetadata.WorkbookSource
                )
                .ToArray();
            var first = original.FirstOrDefault(entry =>
                entry.SenseKey == VocabularySourceMetadata.PrimarySenseKey
            )
                ?? original.FirstOrDefault(entry =>
                    entry.PartOfSpeech == word?.Type
                )
                ?? original.FirstOrDefault()
                ?? group
                    .OrderBy(
                        entry =>
                            EmbeddedVocabularyWorkbook
                                .Entries.GetValueOrDefault(entry.Id)
                                ?.Level,
                        StringComparer.Ordinal
                    )
                    .First();
            var senses = group
                .Select(entry =>
                {
                    var workbook =
                        EmbeddedVocabularyWorkbook.Entries.GetValueOrDefault(
                            entry.Id
                        );
                    return new VocabularySense(
                        entry.Id.ToString("D"),
                        entry.Meaning,
                        entry.PartOfSpeech,
                        entry.Example,
                        null,
                        workbook?.Level,
                        workbook?.Context,
                        workbook?.IpaUS
                    );
                })
                .ToArray();
            var wordLevels = senses
                .Select(sense => sense.Level)
                .Concat(
                    original
                        .SelectMany(entry => levels[entry.Id])
                        .Select(level => level.ToString())
                )
                .Append(word?.Level)
                .OfType<string>()
                .Distinct()
                .Order(StringComparer.Ordinal)
                .ToArray();
            var usPronunciation = senses
                .FirstOrDefault(sense => sense.IpaUS is not null)
                ?.IpaUS;
            if (word is not null)
            {
                result.Add(
                    word with
                    {
                        Vi = first.Meaning,
                        Ipa = first.Ipa ?? word.Ipa,
                        Example = first.Example ?? word.Example,
                        IpaUS = word.IpaUS ?? usPronunciation,
                        Levels = wordLevels,
                        Trans =
                            first.Example is null
                            || first.Example == word.Example
                                ? word.Trans
                                : null,
                        EntryId = first.Id,
                        Source = first.Source,
                        Attribution = first.Attribution,
                        Senses = (word.Senses ?? [])
                            .Concat(senses)
                            .DistinctBy(item =>
                                (SearchKey(item.Vi), item.Type, item.Context)
                            )
                            .ToArray(),
                    }
                );
                continue;
            }
            var firstWorkbook =
                EmbeddedVocabularyWorkbook.Entries.GetValueOrDefault(first.Id);
            result.Add(
                new VocabularyWord(
                    "sql-" + first.Id.ToString("N"),
                    first.DisplayTerm,
                    first.Meaning,
                    firstWorkbook is null ? first.Ipa : null,
                    firstWorkbook?.IpaUS ?? usPronunciation,
                    first.PartOfSpeech,
                    first.Example,
                    null,
                    null,
                    firstWorkbook?.Level ?? wordLevels.FirstOrDefault(),
                    null,
                    null,
                    null,
                    senses,
                    false,
                    false,
                    first.Id,
                    first.Source,
                    first.Attribution,
                    wordLevels
                )
            );
        }
        return result.ToArray();
    }
}
