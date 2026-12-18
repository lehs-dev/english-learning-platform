using System.Text.Json;
using System.Text.Json.Serialization;
using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using static V2Call;

internal static class V2StudioEndpoints
{
    private static readonly JsonSerializerOptions Wire = new(
        JsonSerializerDefaults.Web
    )
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "createLesson", async c =>
        {
            var l = await c.Get<LessonService>()
                .CreateAsync(
                    c.Actor,
                    c.Text("module"),
                    c.Ref("classId"),
                    c.Int("sortNo"),
                    c.Optional("sectionKey") is { } s ? Guid.Parse(s) : null,
                    c.Ct
                );
            c.Status = 201;
            return LessonRow(l, null, null, null);
        });
        V2Call.Map(api, "createDraft", async c =>
        {
            c.Status = 201;
            return VersionRow(
                await c.Get<LessonService>()
                    .DraftAsync(c.Actor, c.Id("lessonId"), Draft(c), c.Ct)
            );
        });
        V2Call.Map(api, "replaceDraft", async c =>
            VersionRow(
                await c.Get<LessonService>()
                    .EditDraftAsync(
                        c.Actor,
                        c.Id("lessonId"),
                        c.Id("versionId"),
                        c.Stamp,
                        Draft(c),
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "publishLesson", async c =>
            VersionRow(
                await c.Get<LessonService>()
                    .PublishAsync(
                        c.Actor,
                        c.Id("lessonId"),
                        c.Id("versionId"),
                        c.Stamp,
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "setLessonVisibility", async c =>
        {
            await c.Get<LessonService>()
                .SetVisibilityAsync(
                    c.Actor,
                    c.Id("lessonId"),
                    c.Stamp,
                    c.Text("visibility"),
                    c.Text("reason"),
                    c.Ct
                );
            c.Status = 204;
            return null;
        });
        V2Call.Map(api, "blockVersion", async c =>
        {
            await c.Get<LessonService>()
                .BlockAsync(
                    c.Actor,
                    c.Id("lessonId"),
                    c.Id("versionId"),
                    c.Stamp,
                    c.Text("reason"),
                    c.Ct
                );
            c.Status = 204;
            return null;
        });
        V2Call.Map(api, "createPathVersion", async c =>
        {
            if (
                c.Body.TryGetProperty("vocabularyItems", out var assignments)
                != (c.Text("kind") == "Vocabulary")
            )
                throw Invalid();
            var groups = c
                .Body.GetProperty("groups")
                .EnumerateArray()
                .Select(g => new PathGroupDraft(
                    g.GetProperty("title").GetString()!,
                    g.GetProperty("items")
                        .EnumerateArray()
                        .Select(r => new PathItemDraft(
                            Parse(r.GetProperty("lessonId").GetString()!),
                            r.TryGetProperty("dayHint", out var h)
                                ? h.GetInt16()
                                : null
                        ))
                        .ToArray(),
                    g.TryGetProperty("cefr", out var l)
                        ? Number(l.GetString()!)
                        : null,
                    g.TryGetProperty("topicId", out var t)
                        ? Parse(t.GetString()!)
                        : null,
                    g.TryGetProperty("skill", out var s) ? s.GetString() : null
                ))
                .ToArray();
            var path = await c.Get<LearningPathService>()
                .DraftAsync(
                    c.Actor,
                    c.Optional("pathKey") is { } k ? Guid.Parse(k) : null,
                    new(
                        c.Text("code"),
                        c.Text("title"),
                        c.Text("kind"),
                        Number(c.Text("minLevel")),
                        Number(c.Text("maxLevel")),
                        groups,
                        c.Ref("topicId"),
                        c.Ref("extendsPathId"),
                        c.Optional("accent")
                    ),
                    c.Ct,
                    c.IfMatch == null
                        ? null
                        : Convert.FromBase64String(c.IfMatch.Trim('"'))
                );
            c.Status = 201;
            if (path.Kind == "Vocabulary")
                await c.Get<VocabularyPublisher>()
                    .ValidateAsync(
                        path.Id,
                        V2VocabularyEndpoints.Input(assignments),
                        true,
                        c.Ct
                    );
            return PathVersion(
                path,
                groups.Sum(g => g.Items.Count),
                await V2VocabularyEndpoints.Stats(c, path.Id)
            );
        });
        V2Call.Map(api, "publishPath", async c =>
        {
            var p = await c.Get<LearningPathService>()
                .PublishAsync(
                    c.Actor,
                    Guid.Parse(c.Text("pathKey")),
                    c.Id("pathId"),
                    c.Stamp,
                    c.Ct
                );
            if (p.Kind == "Vocabulary")
                await c.Get<VocabularyPublisher>()
                    .ValidateAsync(
                        p.Id,
                        await c.Get<IVocabularyQueries>()
                            .LinksAsync(p.Id, c.Ct),
                        false,
                        c.Ct
                    );
            return PathVersion(
                p,
                (
                    await c.Get<ILearningPathStore>().ItemsAsync(p.Id, c.Ct)
                ).Count,
                await V2VocabularyEndpoints.Stats(c, p.Id)
            );
        });
        V2Call.Map(api, "createTopic", async c =>
        {
            c.Status = 201;
            return TopicRow(
                await c.Get<CatalogService>()
                    .CreateTopicAsync(
                        c.Actor,
                        c.Text("slug"),
                        c.Text("title"),
                        checked((short)c.Int("sortNo")!.Value),
                        c.Ref("parentId"),
                        c.Ct
                    )
            );
        });
        V2Call.Map(api, "moveTopic", async c =>
            TopicRow(
                await c.Get<CatalogService>()
                    .MoveTopicAsync(
                        c.Actor,
                        c.Id("topicId"),
                        c.Ref("parentId"),
                        checked((short)c.Int("sortNo")!.Value),
                        c.Ct
                    )
            )
        );
    }

    internal static object TopicRow(Topic t) =>
        new
        {
            topicId = Str(t.Id),
            t.Slug,
            title = t.Name,
            parentId = Str(t.ParentId),
            t.SortNo,
        };

    internal static object LessonRow(
        Lesson l,
        string? title,
        long? draft,
        long? live
    ) =>
        new
        {
            lessonId = Str(l.Id),
            l.Module,
            classId = Str(l.ClassId),
            l.SectionKey,
            l.SortNo,
            l.Visibility,
            l.Stamp,
            title,
            draftVersionId = Str(draft),
            liveVersionId = Str(live),
        };

    internal static object VersionRow(LessonVersion v) =>
        new
        {
            versionId = Str(v.Id),
            lessonId = Str(v.LessonId),
            v.VersionNo,
            v.State,
            publishedAt = Utc(v.PublishedAt),
            v.Stamp,
        };

    private static object PathVersion(
        LearningPathVersion p,
        int lessonCount,
        object? vocabulary
    ) =>
        new
        {
            pathId = Str(p.Id),
            p.PathKey,
            p.VersionNo,
            p.Title,
            p.Kind,
            minLevel = Level(p.MinLevel),
            maxLevel = Level(p.MaxLevel),
            topicId = Str(p.TopicId),
            p.Accent,
            lessonCount,
            vocabulary,
            p.State,
            publishedAt = Utc(p.PublishedAt),
            p.Stamp,
        };

    private static LessonDraft Draft(V2Call c)
    {
        var blocks = c
            .Body.GetProperty("blocks")
            .EnumerateArray()
            .Select(b =>
            {
                string? S(string n) =>
                    b.TryGetProperty(n, out var v) ? v.GetString() : null;
                long? IdField(string n) => S(n) is { } s ? Parse(s) : null;
                var kind = S("kind")!;

                return new BlockDraft(
                    kind,
                    kind == "Document" ? S("markdown") : S("textEn"),
                    S("textVi"),
                    IdField("assetId"),
                    b.TryGetProperty("choices", out var choices)
                        ? choices.Deserialize<ChoiceDraft[]>(Wire)
                        : null,
                    b.GetProperty("required").GetBoolean(),
                    IdField("senseId"),
                    IdField("soundId"),
                    S("unit"),
                    b.TryGetProperty("startMs", out var start)
                        ? start.GetInt32()
                        : null,
                    b.TryGetProperty("endMs", out var end)
                        ? end.GetInt32()
                        : null,
                    S("hint"),
                    S("explanation"),
                    b.TryGetProperty("acceptedAnswers", out var answers)
                        ? answers.Deserialize<string[]>()
                        : null
                );
            })
            .ToArray();
        return new(
            c.Text("title"),
            Number(c.Text("cefr")),
            checked((short)c.Int("minutes")!.Value),
            c.Text("completionRule"),
            blocks,
            c.Body.GetProperty("topicIds")
                .EnumerateArray()
                .Select(v => Parse(v.GetString()!))
                .ToArray(),
            c.Optional("sourceName"),
            c.Optional("sourceUrl"),
            c.Body.TryGetProperty("sourcePublishedAt", out var time)
                ? time.GetDateTime()
                : null
        );
    }
}
