using EStudy.Application.Content.Materials;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.Content.Materials.StudyMaterialContentCodec;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Infrastructure.Content.Materials;

public sealed class StudyMaterialQueries(
    StudyDbContext db,
    EmbeddedStudyCatalog catalog,
    EmbeddedMaterialCatalog source
) : IStudyMaterialReader, IStudyMaterialCatalog
{
    public IReadOnlyDictionary<string, StudyVideo> Videos => source.Videos;

    private Task<VocabularyWord[]>? originalWords;
    private Task<StudyActivityDefinition[]>? activeActivities;

    public IReadOnlyDictionary<string, StudyMaterial> Lessons => source.Lessons;

    public IEnumerable<StudyActivityDefinition> LessonActivities(string id) =>
        catalog.LessonActivities(id);

    public async Task<Dictionary<string, StudyMaterialState>> ReadStatesAsync(
        string? module,
        CancellationToken ct
    )
    {
        var rows = db.Set<StudyMaterialRow>().AsNoTracking();
        if (module is not null)
            rows = rows.Where(row => row.Module == module);
        return await rows.ToDictionaryAsync(
            row => row.Id,
            row => StudyMaterialRowMapper.Capture(row)!,
            ct
        );
    }

    internal Task<StudyActivityDefinition[]> ActivitiesAsync(
        CancellationToken ct
    ) => activeActivities ??= ReadActivitiesAsync(ct);

    private async Task<StudyActivityDefinition[]> ReadActivitiesAsync(
        CancellationToken ct
    )
    {
        var rows = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .Where(row =>
                row.Module != "Vocabulary"
                && (row.IsArchived || row.Published != null)
            )
            .ToArrayAsync(ct);
        var overrides = rows.ToDictionary(
            row => row.Id,
            row =>
                row.IsArchived
                    ? []
                    : StudyMaterialActivityFactory.Create(
                        new(row.Id, row.Module, Decode(row.Published)!),
                        row.Version
                    ),
            StringComparer.Ordinal
        );
        var originals = catalog.Activities.ToLookup(
            activity => activity.Id,
            StringComparer.Ordinal
        );
        return originals
            .SelectMany(group =>
                overrides.TryGetValue(group.Key, out var replacement)
                    ? replacement
                    : (IEnumerable<StudyActivityDefinition>)group
            )
            .Concat(
                overrides
                    .Where(pair => !originals.Contains(pair.Key))
                    .SelectMany(pair => pair.Value)
            )
            .ToArray();
    }

    internal async Task<StudyActivityDefinition?> FindActivityAsync(
        string id,
        string mode,
        CancellationToken ct
    )
    {
        var row = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);
        if (row?.IsArchived == true)
            return null;
        return row?.Published is null
            ? catalog.Find(id, mode)
            : StudyMaterialActivityFactory
                .Create(
                    new(id, row.Module, Decode(row.Published)!),
                    row.Version
                )
                .SingleOrDefault(activity => activity.Mode == mode);
    }

    internal async Task<VocabularyWord[]> WordsAsync(CancellationToken ct)
    {
        var words = (await ReadOriginalWordsAsync(ct)).ToDictionary(
            word => WordKey(word.Id),
            StringComparer.Ordinal
        );
        var rows = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .Where(row =>
                row.Module == "Vocabulary"
                && (row.IsArchived || row.Published != null)
            )
            .ToArrayAsync(ct);
        foreach (var row in rows)
        {
            if (row.IsArchived)
            {
                words.Remove(row.Id);
                continue;
            }
            var data = Decode(row.Published)!;
            var definition = data.Word!;
            var word = words.GetValueOrDefault(row.Id)
                ?? new VocabularyWord(
                    row.Id["tu-vung/".Length..],
                    definition.Term!,
                    definition.Meaning!,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    false,
                    false
                );
            words[row.Id] = word with
            {
                Vi = definition.Meaning!,
                Type = definition.PartOfSpeech,
                Ipa = definition.Ipa,
                Example = definition.Example,
                Trans = definition.ExampleTranslation,
                Topic = data.Topic,
                Level = data.Level,
                EntryId = row.VocabularyEntryId,
                Senses = word
                    .Senses?.Where(sense =>
                        SearchKey(sense.Vi) != SearchKey(word.Vi)
                    )
                    .ToArray(),
                Source = VocabularySourceMetadata.AuthoredSource,
                Attribution = "EStudy",
            };
        }
        return words
            .Values.OrderBy(word => word.En, StringComparer.Ordinal)
            .ToArray();
    }

    internal async Task<Guid?> ReviewEntryIdAsync(
        string wordId,
        CancellationToken ct
    )
    {
        var original = (await ReadOriginalWordsAsync(ct)).FirstOrDefault(word =>
            word.Id == wordId
        );
        if (original?.EntryId is Guid entryId)
            return entryId;
        return await db.Set<StudyMaterialRow>()
            .Where(row => row.Id == WordKey(wordId))
            .Select(row => row.VocabularyEntryId)
            .SingleOrDefaultAsync(ct);
    }

    public async Task<Dictionary<string, string[]>> OpenModesAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var rows = await db
            .Database.SqlQuery<StudyMaterialMode>(
                $"""
                SELECT DISTINCT JSON_VALUE([Payload], '$.activity.id') AS [Id], JSON_VALUE([Payload], '$.activity.mode') AS [Mode]
                FROM [academic].[Sessions]
                WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'InProgress'
                """
            )
            .ToArrayAsync(ct);
        return rows.Where(row => row.Id is not null && row.Mode is not null)
            .GroupBy(
                row => row.Id!.Split(":retry:", StringSplitOptions.None)[0],
                StringComparer.Ordinal
            )
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.Mode!).Distinct().ToArray(),
                StringComparer.Ordinal
            );
    }

    public async Task<Dictionary<string, StudyMaterial>> OriginalsAsync(
        CancellationToken ct
    ) =>
        source
            .Lessons.Values.Concat(
                (await ReadOriginalWordsAsync(ct)).Select(ToMaterial)
            )
            .ToDictionary(row => row.Id, StringComparer.Ordinal);

    public async Task<StudyMaterial?> FindOriginalAsync(
        string id,
        CancellationToken ct
    ) =>
        id.StartsWith("tu-vung/", StringComparison.Ordinal)
            ? (await ReadOriginalWordsAsync(ct))
                .Where(word => WordKey(word.Id) == id)
                .Select(ToMaterial)
                .SingleOrDefault()
            : source.Lessons.GetValueOrDefault(id);

    public Task<VocabularyWord[]> ReadOriginalWordsAsync(
        CancellationToken ct
    ) =>
        originalWords ??= VocabularyLibrary.ReadOriginalWordsAsync(
            db,
            catalog,
            ct
        );

    private static string WordKey(string id) => "tu-vung/" + id;

    private static StudyMaterial ToMaterial(VocabularyWord word) =>
        new(
            WordKey(word.Id),
            "Vocabulary",
            new(
                word.En,
                word.Level,
                word.Topic,
                Word: new(
                    word.En,
                    word.Vi,
                    word.Type,
                    word.Ipa,
                    word.Example,
                    word.Trans
                )
            ),
            word.EntryId
        );
}
