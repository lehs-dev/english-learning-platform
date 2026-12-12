using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicMaterials(
    StudyDbContext db,
    AcademicCatalog catalog,
    AcademicMaterialCatalog source,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    private static readonly string[] Modules =
    [
        "Typing",
        "Vocabulary",
        "Grammar",
        "Pronunciation",
        "Reading",
        "Video",
    ];

    private Task<Word[]>? originalWords;
    private Task<CatalogActivity[]>? activeActivities;

    public async Task<object> ListAsync(Actor actor, CancellationToken ct)
    {
        RequireRead(actor);
        var originals = await OriginalsAsync(ct);
        var rows = await db.Set<AcademicMaterialRow>()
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

    public async Task<object> DetailAsync(
        Actor actor,
        string? id,
        CancellationToken ct
    )
    {
        RequireRead(actor);
        id = ValidateId(id);
        var row = await db.Set<AcademicMaterialRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);
        var original = await OriginalAsync(id, ct);
        return Detail(original, row);
    }

    public async Task<object> SaveDraftAsync(
        Guid actorId,
        DraftInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await RequireAsync(actorId, Permissions.Publish, ct);
        var creating = input.Id is null;
        var id = creating
            ? NewId(input.Module, input.RequestId)
            : ValidateId(input.Id);
        var original = await OriginalAsync(id, ct);
        var row = await db.Set<AcademicMaterialRow>().FindAsync([id], ct);
        if (!creating && row is null && original is null)
            throw AcademicStudy.Missing();
        var module = row?.Module ?? original?.Module ?? input.Module!;
        var data = AcademicMaterialContent.Normalize(
            module,
            input.Data ?? throw AcademicStudy.Invalid("Nhập nội dung học liệu.")
        );
        var published = Decode(row?.Published) ?? original?.Data;
        if (
            module == "Video"
            && published?.MediaKey is { } mediaKey
            && mediaKey != data.MediaKey
        )
            throw AcademicStudy.Invalid(
                "Video đã công bố phải giữ tệp gốc để các phiên đang học phát đúng đoạn."
            );
        if (module == "Typing" && data.Topic is null)
            data = data with { Topic = "Ngân hàng câu chung" };
        if (module == "Vocabulary")
            await RequireUniqueWordAsync(
                id,
                data.Word!.Term!,
                published?.Word?.Term,
                ct
            );
        var payload = Encode(data);
        if (creating && row is not null)
        {
            if (row.Draft == payload || row.Published == payload)
                return Detail(original, row);
            throw Changed();
        }
        RequireRevision(input.Revision, row);
        if (row?.Draft == payload)
            return Detail(original, row);

        row ??= AddRow(id, module, original);
        row.Draft = payload;
        await CommitAsync(actorId, "draft_saved", row, data.Title!, tx, ct);
        return Detail(original, row);
    }

    public async Task<object> SetPublicationAsync(
        Guid actorId,
        StateInput input,
        bool archive,
        CancellationToken ct
    )
    {
        var id = ValidateId(input.Id);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await RequireAsync(
            actorId,
            archive ? Permissions.Unpublish : Permissions.Publish,
            ct
        );
        var original = await OriginalAsync(id, ct);
        var row = await db.Set<AcademicMaterialRow>().FindAsync([id], ct);
        RequireRevision(input.Revision, row);
        if (row is null && original is null)
            throw AcademicStudy.Missing();

        var module = row?.Module ?? original!.Module;
        var published = Decode(row?.Published) ?? original?.Data;
        var draft = Decode(row?.Draft);
        var data = archive ? published ?? draft : draft ?? published;
        if (data is null)
            throw AcademicStudy.Invalid("Học liệu chưa có nội dung.");
        if (
            archive && row?.IsArchived == true
            || !archive && row?.IsArchived != true && draft is null
        )
            return Detail(original, row);
        row ??= AddRow(id, module, original);
        if (!archive && row.Draft is not null)
        {
            AcademicMaterialContent.RequirePublishable(
                new(id, module, data),
                source
            );
            if (module == "Vocabulary")
            {
                await RequireUniqueWordAsync(
                    id,
                    data.Word!.Term!,
                    published?.Word?.Term,
                    ct
                );
                await PublishWordAsync(row, data.Word, ct);
            }
            row.Published = row.Draft;
            row.Draft = null;
            row.Version++;
        }

        if (archive && module == "Vocabulary" && published is not null)
            row.Published ??= Encode(published);
        row.IsArchived = archive;
        await CommitAsync(
            actorId,
            archive ? "archived" : "published",
            row,
            data.Title!,
            tx,
            ct
        );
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
            throw AcademicStudy.Invalid("Chọn một nhóm học liệu hợp lệ.");
        var rows = await db.Set<AcademicMaterialRow>()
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
                    : AcademicMaterialContent.Activities(material, row.Version)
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

    internal Task<CatalogActivity[]> ActivitiesAsync(CancellationToken ct) =>
        activeActivities ??= ReadActivitiesAsync(ct);

    private async Task<CatalogActivity[]> ReadActivitiesAsync(
        CancellationToken ct
    )
    {
        var rows = await db.Set<AcademicMaterialRow>()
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
                    : AcademicMaterialContent.Activities(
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
                    : (IEnumerable<CatalogActivity>)group
            )
            .Concat(
                overrides
                    .Where(pair => !originals.Contains(pair.Key))
                    .SelectMany(pair => pair.Value)
            )
            .ToArray();
    }

    internal async Task<CatalogActivity?> FindActivityAsync(
        string id,
        string mode,
        CancellationToken ct
    )
    {
        var row = await db.Set<AcademicMaterialRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);
        if (row?.IsArchived == true)
            return null;
        return row?.Published is null
            ? catalog.Find(id, mode)
            : AcademicMaterialContent
                .Activities(
                    new(id, row.Module, Decode(row.Published)!),
                    row.Version
                )
                .SingleOrDefault(activity => activity.Mode == mode);
    }

    internal async Task<Word[]> WordsAsync(CancellationToken ct)
    {
        var words = (await OriginalWordsAsync(ct)).ToDictionary(
            word => WordKey(word.Id),
            StringComparer.Ordinal
        );
        var rows = await db.Set<AcademicMaterialRow>()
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
                ?? new Word(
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
                Source = AcademicVocabulary.Source,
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
        var original = (await OriginalWordsAsync(ct)).FirstOrDefault(word =>
            word.Id == wordId
        );
        if (original?.EntryId is Guid entryId)
            return entryId;
        return await db.Set<AcademicMaterialRow>()
            .Where(row => row.Id == WordKey(wordId))
            .Select(row => row.VocabularyEntryId)
            .SingleOrDefaultAsync(ct);
    }

    private async Task PublishWordAsync(
        AcademicMaterialRow row,
        StudyWordContent definition,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        if (row.VocabularyEntryId is not Guid id)
        {
            id = AcademicBootstrap.Stable("academic-word:" + row.Id);
            row.VocabularyEntryId = id;
            db.Add(
                VocabularyEntry.Create(
                    id,
                    "en",
                    AcademicVocabulary.ManagedSense,
                    definition.Term!,
                    definition.Meaning!,
                    AcademicVocabulary.Source,
                    LocalDemoVocabulary.LicenseCode,
                    "EStudy",
                    "Biên soạn trong cổng quản trị EStudy.",
                    revision,
                    definition.Ipa,
                    definition.PartOfSpeech,
                    definition.Example
                )
            );
            return;
        }
        var entry = await db.Set<VocabularyEntry>().FindAsync([id], ct)
            ?? throw AcademicStudy.Missing();
        entry.ReviseDefinition(
            definition.Meaning!,
            definition.Ipa,
            definition.PartOfSpeech,
            definition.Example,
            revision
        );
    }

    private async Task<Dictionary<string, string[]>> OpenModesAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var rows = await db
            .Database.SqlQuery<OpenMode>(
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
                (await OriginalWordsAsync(ct)).Select(ToMaterial)
            )
            .ToDictionary(row => row.Id, StringComparer.Ordinal);

    private async Task<StudyMaterial?> OriginalAsync(
        string id,
        CancellationToken ct
    ) =>
        id.StartsWith("tu-vung/", StringComparison.Ordinal)
            ? (await OriginalWordsAsync(ct))
                .Where(word => WordKey(word.Id) == id)
                .Select(ToMaterial)
                .SingleOrDefault()
            : source.Lessons.GetValueOrDefault(id);

    private Task<Word[]> OriginalWordsAsync(CancellationToken ct) =>
        originalWords ??= AcademicVocabulary.ReadOriginalWordsAsync(
            db,
            catalog,
            ct
        );

    private static string WordKey(string id) => "tu-vung/" + id;

    private static StudyMaterial ToMaterial(Word word) =>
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

    private async Task RequireUniqueWordAsync(
        string id,
        string term,
        string? publishedTerm,
        CancellationToken ct
    )
    {
        var normalized = VocabularyEntry.NormalizeTerm(term);
        if (publishedTerm is not null && term != publishedTerm)
            throw AcademicStudy.Invalid(
                "Từ đã công bố phải giữ nguyên cách viết để giữ thẻ ôn đã lưu."
            );
        var existing = (await OriginalWordsAsync(ct)).Any(word =>
            WordKey(word.Id) != id
            && VocabularyEntry.NormalizeTerm(word.En) == normalized
        );
        var custom = await db.Set<AcademicMaterialRow>()
            .AsNoTracking()
            .Where(row => row.Module == "Vocabulary" && row.Id != id)
            .Select(row => new { row.Draft, row.Published })
            .ToArrayAsync(ct);
        if (
            existing
            || custom.Any(row => SameTerm(row.Draft) || SameTerm(row.Published))
        )
            throw AcademicStudy.Invalid("Từ này đã có trong kho học liệu.");

        bool SameTerm(string? json) =>
            Decode(json)?.Word?.Term is { } other
            && VocabularyEntry.NormalizeTerm(other) == normalized;
    }

    private AcademicMaterialRow AddRow(
        string id,
        string module,
        StudyMaterial? original
    )
    {
        var row = new AcademicMaterialRow
        {
            Id = id,
            Module = module,
            Version = original is null ? 0 : 1,
            VocabularyEntryId = original?.VocabularyEntryId,
        };
        db.Add(row);
        return row;
    }

    private async Task CommitAsync(
        Guid actorId,
        string action,
        AcademicMaterialRow row,
        string title,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken ct
    )
    {
        row.Revision = Guid.NewGuid();
        row.UpdatedAt = clock.GetUtcNow();
        db.Add(
            new GovernanceAuditLog(
                actorId,
                "academic.material." + action,
                "AcademicMaterial",
                AcademicBootstrap.Stable("academic-material:" + row.Id),
                row.UpdatedAt,
                row.Revision,
                new
                {
                    materialId = row.Id,
                    row.Module,
                    title,
                    version = row.Version,
                }
            )
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task RequireAsync(
        Guid actorId,
        string permission,
        CancellationToken ct
    )
    {
        var actor = await identity.GetActorAsync(actorId, ct);
        if (
            actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(permission)
        )
            throw Denied();
    }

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

    private static object Detail(
        StudyMaterial? original,
        AcademicMaterialRow? row
    ) =>
        new
        {
            item = Summary(original, row),
            data = Decode(row?.Draft)
                ?? Decode(row?.Published)
                ?? original!.Data,
        };

    private static MaterialSummary Summary(
        StudyMaterial? original,
        AcademicMaterialRow? row
    )
    {
        var published = Decode(row?.Published) ?? original?.Data;
        var data = Decode(row?.Draft)
            ?? published
            ?? throw AcademicStudy.Missing();
        return new(
            row?.Id ?? original!.Id,
            row?.Module ?? original!.Module,
            data.Title!,
            data.Level,
            row?.IsArchived == true ? "Archived"
                : published is null ? "Draft"
                : "Published",
            row?.Draft is not null,
            row?.Revision,
            row?.UpdatedAt
        );
    }

    private static string NewId(string? module, Guid? request)
    {
        if (request is null || request == Guid.Empty)
            throw AcademicStudy.Invalid("Thiếu mã yêu cầu tạo học liệu.");
        var prefix = module switch
        {
            "Typing" => "go-cau/kho-chung/",
            "Vocabulary" => "tu-vung/word-",
            "Grammar" => "ngu-phap/",
            "Pronunciation" => "phat-am/",
            "Reading" => "luyen-dich-thuat/bai-doc/",
            "Video" => "video/",
            _ => throw AcademicStudy.Invalid("Chọn một nhóm học liệu hợp lệ."),
        };
        return prefix + request.Value.ToString("N");
    }

    private static string ValidateId(string? id) =>
        id is { Length: > 0 and <= 240 } && !id.Any(char.IsControl)
            ? id
            : throw AcademicStudy.Invalid("Mã học liệu không hợp lệ.");

    private static void RequireRevision(
        Guid? expected,
        AcademicMaterialRow? row
    )
    {
        if (expected != row?.Revision)
            throw Changed();
    }

    private static UseCaseException Changed() =>
        new(
            409,
            "academic.material_changed",
            "Học liệu đã thay đổi. Hãy tải lại trước khi lưu."
        );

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
