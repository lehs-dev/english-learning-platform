using System.Text.Json;
using EStudy.Application.Catalog;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Retention.Lexicon;
using static V2Call;

internal static class V2VocabularyEndpoints
{
    private static IVocabularyQueries Q(V2Call c) =>
        c.Get<IVocabularyQueries>();

    private static object Summary(List<ImportedWord> rows)
    {
        var first = rows.FirstOrDefault() ?? throw Missing();
        return new
        {
            importId = Str(first.Batch),
            first.Collection,
            state = "Ready",
            totalRows = rows.Count,
            approvedRows = rows.Count(x => x.State == "Approved"),
        };
    }

    private static object Row(
        ImportedWord x,
        List<EStudy.Domain.Catalog.Topic> topics
    ) =>
        new
        {
            rowId = Str(x.Id),
            sourceLabel = x.Label,
            partOfSpeech = x.Part,
            x.Level,
            wordId = Str(x.WordId),
            suggestedTopicIds = topics
                .Where(t =>
                    x.Label.Contains(t.Name, StringComparison.OrdinalIgnoreCase)
                    || t.Name.Contains(
                        x.Label,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .Select(t => Str(t.Id)),
            topicIds = JsonSerializer
                .Deserialize<long[]>(x.Topics)!
                .Select(t => Str(t)),
            x.State,
            errors = x.WordId == null
                ? new[] { "Chưa ghép từ điển" }
                : Array.Empty<string>(),
            x.Stamp,
        };

    private static long[] Ids(JsonElement row, string key) =>
        row.GetProperty(key)
            .EnumerateArray()
            .Select(x => Parse(x.GetString()!))
            .ToArray();

    internal static VocabularyLink[] Input(JsonElement items) =>
        items
            .EnumerateArray()
            .Select(x => new VocabularyLink(
                Parse(x.GetProperty("wordId").GetString()!),
                x.GetProperty("level").GetString()!,
                Ids(x, "topicIds"),
                Ids(x, "lessonIds")
            ))
            .GroupBy(x => (x.Level, x.WordId))
            .Select(g => new VocabularyLink(
                g.Key.WordId,
                g.Key.Level,
                g.SelectMany(x => x.Topics).Distinct().ToArray(),
                g.SelectMany(x => x.Lessons).Distinct().ToArray()
            ))
            .ToArray();

    internal static async Task<object?> Stats(V2Call c, long path)
    {
        var links = await Q(c).LinksAsync(path, c.Ct);
        if (links.Length == 0)
            return null;
        var completed = await Q(c).CompletedAsync(c.Actor, path, c.Ct);
        var words = links.GroupBy(x => x.WordId);
        return new
        {
            wordCount = words.Count(),
            completedWordCount = words.Count(g =>
                g.All(x => x.Lessons.All(completed.Contains))
            ),
            levels = links
                .GroupBy(x => x.Level)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    level = g.Key,
                    wordCount = g.Count(),
                    completedWordCount = g.Count(x =>
                        x.Lessons.All(completed.Contains)
                    ),
                }),
        };
    }

    internal static void MapEditorial(RouteGroupBuilder api)
    {
        V2Call.Map(api, "reviewVocabularySource", async c =>
        {
            var review = await c.Get<VocabularyPublisher>()
                .ReviewAsync(
                    c.Id("importId"),
                    c.Query("q") ?? "",
                    c.Query("level") ?? "",
                    c.Ct
                );
            var rows = review.Rows;
            var (items, nextCursor) = c.Slice(
                review.Filtered.Where(r =>
                    c.Query("state") switch
                    {
                        null => true,
                        "Ready" => r.State == "Pending"
                            && !review.Issues.ContainsKey(r.Id),
                        "NeedsReview" => review.Issues.ContainsKey(r.Id),
                        var state => r.State == state,
                    }
                )
            );
            return new
            {
                readyRows = review.Ready.Length,
                newEntries = review.Ready.Count(r => r.WordId == null),
                needsReviewRows = review.Issues.Count,
                reviewStamp = Convert.ToBase64String(review.Stamp),
                totalRows = rows.Count,
                approvedRows = rows.Count(x => x.State == "Approved"),
                rejectedRows = rows.Count(x => x.State == "Rejected"),
                collection = rows.FirstOrDefault()?.Collection
                    ?? throw Missing(),
                items = items.Select(x =>
                {
                    var source =
                        x.Source == null
                            ? null
                            : JsonSerializer.Deserialize<ImportLine>(x.Source);
                    return new
                    {
                        rowId = Str(x.Id),
                        sourceLabel = x.Label,
                        partOfSpeech = x.Part,
                        wordId = Str(x.WordId),
                        x.Level,
                        x.State,
                        x.Stamp,
                        issues = review.Issues.GetValueOrDefault(x.Id) ?? [],
                        sourceNumber = source?.SourceNumber,
                        originalPart = source?.OriginalPart,
                        ipaUs = source?.IpaUs,
                        meaningVi = source?.MeaningVi,
                        exampleEn = source?.ExampleEn,
                        exampleVi = source?.ExampleVi,
                        note = source?.Note,
                        topicIds = JsonSerializer
                            .Deserialize<long[]>(x.Topics)!
                            .Select(t => Str(t)),
                    };
                }),
                nextCursor,
            };
        });
        V2Call.Map(
            api,
            "approveVocabularyBatch",
            async c =>
            {
                var result = await c.Get<VocabularyPublisher>()
                    .ApproveReadyAsync(
                        c.Actor,
                        c.Id("importId"),
                        c.Ref("topicId") ?? throw Invalid(),
                        c.Text("q"),
                        c.Text("level"),
                        c.Stamp,
                        c.Ct
                    );
                return new
                {
                    approvedRows = result.Approved,
                    createdEntries = result.Created,
                };
            },
            (c, _) =>
                c.Get<EStudy.Application.Common.IPlatformSession>()
                    .RequireAsync(c.Actor, "selfstudy.edit", c.Ct)
        );
        V2Call.Map(api, "publishVocabularyEntry", async c =>
        {
            var saved = await c.Get<VocabularyPublisher>()
                .PublishEntryAsync(
                    c.Actor,
                    c.Id("importId"),
                    c.Id("rowId"),
                    c.Stamp,
                    c.Get<LexiconService>(),
                    c.Ct
                );
            return new
            {
                wordId = Str(saved.WordId),
                senseId = Str(saved.SenseId),
            };
        });
    }

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "importVocabulary", async c =>
        {
            var form = await c.FormAsync();
            var file = form.Files.GetFile("file") ?? throw Invalid();
            if (
                form.Files.Count != 1
                || file.Length is < 1 or > 12000000
                || !file.FileName.EndsWith(
                    ".xlsx",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                throw Invalid();
            using var stream = file.OpenReadStream();
            var id = await c.Get<VocabularyPublisher>()
                .ImportAsync(form["collection"].ToString(), stream, c.Ct);
            c.Status = 201;
            return Summary(await Q(c).LoadAsync(id, c.Ct));
        });
        V2Call.Map(api, "getVocabularyImport", async c =>
        {
            var rows = await Q(c).LoadAsync(c.Id("importId"), c.Ct);
            var topics = await c.Get<ILibraryQueries>().TopicsAsync(null, c.Ct);
            var (items, nextCursor) = c.Slice(
                rows.Where(r =>
                        c.Query("state") == null || r.State == c.Query("state")
                    )
                    .Select(x => Row(x, topics))
            );
            return new
            {
                batch = Summary(rows),
                items,
                nextCursor,
            };
        });
        V2Call.Map(api, "decideVocabularyRow", async c =>
        {
            var approved = c.Text("decision") == "Approve";
            var row = await c.Get<VocabularyPublisher>()
                .DecideAsync(
                    c.Id("importId"),
                    c.Id("rowId"),
                    approved ? c.Ref("wordId") : null,
                    c.Optional("level"),
                    approved ? Ids(c.Body, "topicIds") : [],
                    c.Stamp,
                    c.Ct
                );
            return Row(
                row,
                await c.Get<ILibraryQueries>().TopicsAsync(null, c.Ct)
            );
        });
        V2Call.Map(api, "getVocabularyProgress", async c =>
        {
            var id = c.Id("pathId");
            var p = (
                await c.Get<PlanningService>().PathsAsync(c.Actor, c.Ct)
            ).SingleOrDefault(x => x.Id == id && x.Kind == "Vocabulary")
                ?? throw Missing();
            var links = await Q(c).LinksAsync(id, c.Ct);
            var done = await Q(c).CompletedAsync(c.Actor, id, c.Ct);
            var (rows, nextCursor) = c.Slice(
                links.Where(x =>
                    (c.Query("level") == null || c.Query("level") == x.Level)
                    && (
                        c.Query("topicId") == null
                        || x.Topics.Contains(Parse(c.Query("topicId")!))
                    )
                )
            );
            var items = new List<object>();
            var words = c.Get<ILexiconStore>();
            foreach (var x in rows)
            {
                var entry = await words.EntryAsync(x.WordId, c.Ct);
                if (entry?.State != "Live")
                    throw Missing();
                var senses = (await words.LookupAsync(entry.Headword, c.Ct))
                    .Single(w => w.Id == x.WordId)
                    .Senses;
                items.Add(
                    new
                    {
                        word = new
                        {
                            wordId = Str(x.WordId),
                            entry.Headword,
                            displayLevel = x.Level,
                            partsOfSpeech = new[] { entry.PartOfSpeech },
                            shortMeaningVi = senses.FirstOrDefault()?.MeaningVi,
                            entry.IpaUk,
                            entry.IpaUs,
                        },
                        x.Level,
                        topicIds = x.Topics.Select(t => Str(t)),
                        lessonIds = x.Lessons.Select(l => Str(l)),
                        completed = x.Lessons.All(done.Contains),
                    }
                );
            }
            return new
            {
                pathId = Str(id),
                p.VersionNo,
                stats = await Stats(c, id) ?? throw Missing(),
                items,
                nextCursor,
            };
        });
    }
}
