using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content.Materials;
using EStudy.Application.Identity;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Infrastructure.SelfStudy.Catalog.EmbeddedStudyCatalog;

namespace EStudy.Infrastructure.Content.Materials;

public sealed class StudyMaterialQueries(
    StudyDbContext db,
    EmbeddedStudyCatalog catalog,
    EmbeddedMaterialCatalog source
) : IStudyMaterialQueries, IStudyMaterialCatalog
{
    public IReadOnlyDictionary<string, StudyVideo> Videos => source.Videos;

    private static readonly string[] Modules =
    [
        "Typing",
        "Vocabulary",
        "Grammar",
        "Pronunciation",
        "Reading",
        "Video",
    ];

    private Task<VocabularyWord[]>? originalWords;
    private Task<StudyActivityDefinition[]>? activeActivities;

    public async Task<object> ListAsync(Actor actor, CancellationToken ct)
    {
        RequireRead(actor);
        var originals = await OriginalsAsync(ct);
        var rows = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .ToDictionaryAsync(row => row.Id, ct);
        var items = originals
            .Keys.Concat(rows.Keys)
            .Distinct(StringComparer.Ordinal)
            .Select(id =>
                Summary(
                    originals.GetValueOrDefault(id),
                    rows.GetValueOrDefault(id)
                )
            )
            .OrderByDescending(item => item.UpdatedAt)
            .ThenBy(item => item.Module)
            .ThenBy(item => item.Title)
            .ToArray();
        return new
        {
            items,
            canEdit = actor.Has(Permissions.Publish),
            canArchive = actor.Has(Permissions.Unpublish),
            videos = source.Videos.Values.Select(video => new
            {
                video.Key,
                video.Title,
                video.Cues,
                source.Lessons["video/" + video.Key].Data.Pairs,
            }),
        };
    }

    public async Task<StudyMaterialDetailResponse> DetailAsync(
        Actor actor,
        string? id,
        CancellationToken ct
    )
    {
        RequireRead(actor);
        id = ValidateId(id);
        var row = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);
        var original = await FindOriginalAsync(id, ct);
        return Detail(original, row);
    }

    public async Task<object> LearnerLessonsAsync(
        Guid learner,
        string? module,
        CancellationToken ct
    )
    {
        if (
            module is null
            || module == "Vocabulary"
            || !Modules.Contains(module)
        )
            throw SelfStudyErrors.Invalid("Chọn một nhóm học liệu hợp lệ.");
        var rows = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .Where(row => row.Module == module)
            .ToDictionaryAsync(row => row.Id, ct);
        var open = rows.Values.Any(row =>
            row.IsArchived || row.Published != null
        )
            ? await OpenModesAsync(learner, ct)
            : [];
        var lessons = new List<object>();
        foreach (
            var id in source
                .Lessons.Values.Where(item => item.Module == module)
                .Select(item => item.Id)
                .Concat(rows.Keys)
                .Distinct(StringComparer.Ordinal)
        )
        {
            var row = rows.GetValueOrDefault(id);
            var original = source.Lessons.GetValueOrDefault(id);
            var data = Decode(row?.Published) ?? original?.Data;
            if (
                data is null
                || row?.IsArchived == true && !open.ContainsKey(id)
            )
                continue;
            var material = new StudyMaterial(id, module, data);
            var modes = (
                row?.Published is null
                    ? catalog.LessonActivities(id)
                    : StudyMaterialActivityFactory.Create(material, row.Version)
            ).ToArray();
            // A learner can finish a pinned mode after it has been removed from a newer edition.
            var availableModes =
                row?.IsArchived == true
                    ? open[id]
                    : modes
                        .Select(activity => activity.Mode)
                        .Concat(open.GetValueOrDefault(id) ?? [])
                        .Distinct();
            var pairs = data.Pairs ?? [];
            var video = data.MediaKey is not null
                ? source.Videos[data.MediaKey]
                : null;
            lessons.Add(
                new
                {
                    id,
                    module,
                    data.Title,
                    data.Level,
                    data.Topic,
                    data.Body,
                    data.Symbol,
                    data.Examples,
                    data.Notes,
                    modes = availableModes.ToArray(),
                    practice = row?.IsArchived == true
                        ? null
                        : modes.ToDictionary(
                            activity => activity.Mode,
                            activity =>
                            {
                                var first = activity.Items[0];
                                return new
                                {
                                    count = activity.Items.Length,
                                    scored = activity.Items.Any(item =>
                                        item.Type is "text" or "choice"
                                    ),
                                    sample = activity.Mode
                                        is "listen"
                                            or "contrast"
                                        ? new
                                        {
                                            first.Id,
                                            first.Audio,
                                            first.Cue,
                                        }
                                    : first.Cue.HasValue
                                        ? new
                                        {
                                            first.Id,
                                            Audio = (string?)null,
                                            first.Cue,
                                        }
                                    : null,
                                };
                            }
                        ),
                    itemCount = module == "Grammar"
                        ? data.Questions?.Length ?? 0
                        : pairs.Length,
                    isArchived = row?.IsArchived == true,
                    pairs = module == "Pronunciation"
                    || module == "Reading" && !material.IsSentenceTranslation
                        ? pairs
                            .Select(pair => new { pair.En, pair.Vi })
                            .ToArray()
                        : null,
                    video = video is null
                        ? null
                        : new
                        {
                            media = video.Path,
                            video.Duration,
                            customCaptions = row?.Published is not null,
                            cues = video
                                .Cues.Select(
                                    (cue, index) =>
                                        new
                                        {
                                            cue.Start,
                                            cue.End,
                                            pairs[index].En,
                                            pairs[index].Vi,
                                        }
                                )
                                .ToArray(),
                        },
                }
            );
        }
        return lessons;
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

    private async Task<Dictionary<string, string[]>> OpenModesAsync(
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

    private async Task<Dictionary<string, StudyMaterial>> OriginalsAsync(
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

    private static void RequireRead(Actor actor)
    {
        if (
            actor.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !(
                actor.Has(Permissions.Publish)
                || actor.Has(Permissions.Unpublish)
                || actor.Has(Permissions.Review)
            )
        )
            throw Denied();
    }

    private static StudyMaterialDetailResponse Detail(
        StudyMaterial? original,
        StudyMaterialRow? row
    ) =>
        StudyMaterialProjection.Detail(
            original,
            StudyMaterialRowMapper.Capture(row)
        );

    private static StudyMaterialSummary Summary(
        StudyMaterial? original,
        StudyMaterialRow? row
    ) =>
        StudyMaterialProjection.Summary(
            original,
            StudyMaterialRowMapper.Capture(row)
        );

    private static string ValidateId(string? id) =>
        id is { Length: > 0 and <= 240 } && !id.Any(char.IsControl)
            ? id
            : throw SelfStudyErrors.Invalid("Mã học liệu không hợp lệ.");

    private static UseCaseException Denied() =>
        new(
            403,
            "academic.material_denied",
            "Bạn chưa được cấp quyền quản lý học liệu tự học."
        );

    private static string Encode(StudyMaterialContent data) =>
        JsonSerializer.Serialize(data, Json);

    private static StudyMaterialContent? Decode(string? json) =>
        json is null
            ? null
            : JsonSerializer.Deserialize<StudyMaterialContent>(json, Json);
}
