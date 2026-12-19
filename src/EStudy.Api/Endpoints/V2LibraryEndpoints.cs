using System.Text.Json;
using System.Text.Json.Serialization;
using EStudy.Application.Catalog;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Catalog;
using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;
using static V2Call;
using static V2StudioEndpoints;

internal static class V2LibraryEndpoints
{
    private static bool Match(V2Call c, string key, string? value) =>
        c.Query(key) is not { } filter || filter == value;

    private static bool Search(V2Call c, string? value) =>
        string.IsNullOrWhiteSpace(c.Query("q"))
        || value?.Contains(
            c.Query("q")!.Trim(),
            StringComparison.OrdinalIgnoreCase
        ) == true;

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listTopics", async c =>
            c.Page(
                (
                    await c.Get<ILibraryQueries>()
                        .TopicsAsync(c.Query("module"), c.Ct)
                )
                    .Where(t => Match(c, "parentId", Str(t.ParentId)))
                    .Select(TopicRow)
            )
        );
        V2Call.Map(api, "listStudioLessons", async c =>
        {
            var editor = c.Command.User;
            var rows = await c.Get<ILibraryQueries>()
                .StudioAsync(
                    c.Actor,
                    editor.Permissions.Contains("lesson.read.all"),
                    c.Ct
                );
            // The admin self-study catalog and path picker omit classId.
            // Keep an explicit Class filter and a teacher's own list available.
            var selfStudy =
                editor.Permissions.Contains("admin.access")
                && c.Query("classId") == null
                && c.Query("module") != "Class";
            return c.Page(
                rows.Where(x =>
                        (!selfStudy || x.Lesson.ClassId == null)
                        && Match(c, "module", x.Lesson.Module)
                        && Match(c, "classId", Str(x.Lesson.ClassId))
                        && Match(c, "visibility", x.Lesson.Visibility)
                        && Search(c, x.Draft?.Title ?? x.Live?.Title)
                    )
                    .Select(Row)
            );
        });
        V2Call.Map(api, "previewDraft", async c =>
        {
            var preview = await c.Get<LessonService>()
                .PreviewAsync(
                    c.Actor,
                    c.Id("lessonId"),
                    c.Id("versionId"),
                    c.Ct
                );
            var v = preview.Version;
            var topics = await c.Get<ILibraryQueries>()
                .TopicsForAsync([v.Id], c.Ct);
            var draft = new
            {
                v.Title,
                cefr = Level(v.Cefr),
                v.Minutes,
                completionRule = v.CompletionRule == "SelfPaced"
                    ? "Manual"
                    : v.CompletionRule,
                topicIds = topics.Select(t => Str(t.TopicId)),
                blocks = preview.Parts.Select(part =>
                    Block(part.Block, part.Choices)
                ),
                v.SourceName,
                v.SourceUrl,
                sourcePublishedAt = Utc(v.SourcePublishedAt),
            };
            var row = (
                await c.Get<ILibraryQueries>()
                    .StudioAsync(
                        c.Actor,
                        c.Command.User.Permissions.Contains("lesson.read.all"),
                        c.Ct
                    )
            ).Single(x => x.Lesson.Id == preview.Lesson.Id);
            return new
            {
                lesson = Row(row),
                version = VersionRow(v),
                draft = JsonSerializer.SerializeToElement(
                    draft,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    {
                        DefaultIgnoreCondition =
                            JsonIgnoreCondition.WhenWritingNull,
                    }
                ),
            };
        });
        V2Call.Map(api, "listLessons", async c =>
            c.Page(
                (await Cards(c)).Values.Where(x =>
                    Match(c, "module", x.module)
                    && Match(c, "cefr", x.cefr)
                    && Search(c, x.title)
                    && (
                        c.Query("topicId") == null
                        || x.topicIds.Contains(c.Query("topicId"))
                    )
                    && (
                        c.Query("mode") == null
                        || x.availableModes.Contains(c.Query("mode"))
                    )
                )
            )
        );
        V2Call.Map(api, "getPath", c => Paths(c, true));
        V2Call.Map(api, "listPaths", c => Paths(c, false));
    }

    private static object Row(StudioLesson x) =>
        LessonRow(
            x.Lesson,
            x.Draft?.Title ?? x.Live?.Title,
            x.Draft?.Id,
            x.Live?.Id
        );

    private static object Block(LessonBlock b, IReadOnlyList<Choice> choices) =>
        new
        {
            b.Kind,
            b.Required,
            textEn = b.Kind == "Document" ? null : b.TextEn,
            markdown = b.Kind == "Document" ? b.TextEn : null,
            b.TextVi,
            assetId = Str(b.AssetId),
            senseId = Str(b.SenseId),
            soundId = Str(b.SoundId),
            b.Unit,
            b.StartMs,
            b.EndMs,
            b.Hint,
            b.Explanation,
            acceptedAnswers = b.AcceptedJson == null
                ? null
                : JsonSerializer.Deserialize<string[]>(b.AcceptedJson),
            choices = choices.Count == 0
                ? null
                : choices.Select(o => new { o.Label, o.IsCorrect }),
        };

    private sealed record Card(
        string lessonId,
        string title,
        string module,
        string cefr,
        short minutes,
        string?[] topicIds,
        string[] availableModes,
        string defaultMode
    );

    private static async Task<Dictionary<long, Card>> Cards(V2Call c)
    {
        var library = c.Get<ILibraryQueries>();
        var lessons = await library.PublishedAsync(c.Ct);
        var topics = (
            await library.TopicsForAsync(
                lessons.Select(l => l.VersionId).ToArray(),
                c.Ct
            )
        ).ToLookup(t => t.VersionId);
        var cards = new Dictionary<long, Card>();
        foreach (var l in lessons)
        {
            var material = await c.Get<IAttemptLessons>()
                .MaterialAsync(l.VersionId, c.Ct);
            var modes = new List<string>();
            foreach (
                var mode in new[]
                {
                    "Standard",
                    "Typing",
                    "Dictation",
                    "Shadowing",
                    "Flashcards",
                    "Deep",
                    "Quiz",
                    "ListenSpeak",
                    "ViEn",
                    "EnVi",
                    "Read",
                }
            )
            {
                try
                {
                    var resolved = StudyModePolicy.Resolve(
                        material,
                        mode,
                        "Study"
                    );
                    if (!modes.Contains(resolved))
                        modes.Add(resolved);
                }
                catch (DomainException)
                {
                    continue;
                }
            }
            if (modes.Count > 0)
                cards.Add(
                    l.LessonId,
                    new(
                        Str(l.LessonId)!,
                        l.Title,
                        l.Module,
                        Level(l.Cefr),
                        l.Minutes,
                        topics[l.VersionId]
                            .Select(t => Str(t.TopicId))
                            .ToArray(),
                        modes.ToArray(),
                        modes[0]
                    )
                );
        }
        return cards;
    }

    private static async Task<object?> Paths(V2Call c, bool detail)
    {
        var paths = await c.Get<PlanningService>().PathsAsync(c.Actor, c.Ct);
        var store = c.Get<ILearningPathStore>();
        var cards = await Cards(c);
        var rows = new List<object>();
        foreach (var p in paths)
        {
            if (detail && p.Id != c.Id("pathId"))
                continue;
            if (
                !Match(c, "kind", p.Kind)
                || !Match(c, "topicId", Str(p.TopicId))
                || !Match(c, "accent", p.Accent)
                || !Search(c, p.Title)
                || c.Query("cefr") is { } level
                    && (
                        Number(level) < p.MinLevel || Number(level) > p.MaxLevel
                    )
            )
                continue;
            var items = await store.ItemsAsync(p.Id, c.Ct);
            if (
                !items.Any(i =>
                    cards.ContainsKey(i.LessonId)
                    && Match(c, "module", i.Module)
                )
            )
                continue;
            var lessonCount = items.Count(i => cards.ContainsKey(i.LessonId));
            var row = new Dictionary<string, object?>
            {
                { "pathId", Str(p.Id) },
                { "pathKey", p.PathKey },
                { "versionNo", p.VersionNo },
                { "title", p.Title },
                { "kind", p.Kind },
                { "minLevel", Level(p.MinLevel) },
                { "maxLevel", Level(p.MaxLevel) },
                { "topicId", Str(p.TopicId) },
                { "accent", p.Accent },
                { "lessonCount", lessonCount },
                {
                    "vocabulary",
                    p.Kind == "Vocabulary"
                        ? await V2VocabularyEndpoints.Stats(c, p.Id)
                        : null
                },
            };
            if (detail)
            {
                row["groups"] = (await store.GroupsAsync(p.Id, c.Ct))
                    .OrderBy(g => g.SortNo)
                    .Select(g => new
                    {
                        groupId = Str(g.Id),
                        g.Title,
                        g.SortNo,
                        items = items
                            .Where(i =>
                                i.GroupId == g.Id
                                && cards.ContainsKey(i.LessonId)
                            )
                            .OrderBy(i => i.SortNo)
                            .Select(i => new
                            {
                                lesson = cards[i.LessonId],
                                i.SortNo,
                                i.DayHint,
                            }),
                    });
                return row;
            }
            rows.Add(row);
        }
        return detail ? throw Missing() : c.Page(rows);
    }
}
