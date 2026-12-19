using EStudy.Application.Catalog;
using EStudy.Application.Learning.Knowledge;
using Microsoft.EntityFrameworkCore;

internal sealed class LearningContent(Month month)
{
    internal readonly CancellationToken ct = CancellationToken.None;
    internal readonly List<(
        long Topic,
        string Theme,
        string Name,
        string En,
        string Vi,
        string Grammar,
        string Prompt,
        string Yes,
        string No
    )> texts = [];
    internal readonly Dictionary<
        long,
        (string Mode, string Answer, string Error, short Correct)
    > answers = [];
    internal readonly List<long> senses = [];

    internal static BlockDraft Quiz(
        string question,
        string yes,
        string no,
        bool swap = false
    ) =>
        new(
            "Quiz",
            question,
            Choices: swap
                ? [new(no, false), new(yes, true)]
                : [new(yes, true), new(no, false)]
        );

    internal async Task<long> Upload(
        Guid owner,
        string file,
        bool teacher = false
    )
    {
        var bytes = await File.ReadAllBytesAsync("client/public/media/" + file);
        var video = file.EndsWith(".mp4");
        var mime = video ? "video/mp4" : "audio/wav";
        var info = await month
            .Use<IUploadQueries>()
            .InspectAsync(mime, bytes, ct);
        if (!info.Valid)
            throw new InvalidOperationException("Check FFmpeg and " + file);
        var asset = await month
            .Use<CatalogService>()
            .RegisterAssetAsync(
                owner,
                video ? "Video" : "Audio",
                "Lesson/"
                    + Guid.NewGuid().ToString("N")
                    + Path.GetExtension(file),
                null,
                null,
                info.DurationMs,
                ct,
                teacher
            );
        await month.Use<IUploadQueries>().SaveAsync(asset.Id, mime, bytes, ct);
        if (teacher)
            await month
                .Use<CatalogService>()
                .CompleteUploadAsync(owner, asset.Id, ct);
        else
            await month
                .Use<CatalogService>()
                .ApproveAssetAsync(owner, asset.Id, ct);
        return asset.Id;
    }

    internal async Task<long> Publish(
        string module,
        string title,
        byte level,
        long topic,
        BlockDraft[] blocks,
        string rule = "AllRequired",
        long? knowledge = null,
        string mode = "Typing",
        string? error = null
    )
    {
        var l = await month
            .Use<LessonService>()
            .CreateAsync(month.editor, module, null, null, null, ct);
        var draft = await month
            .Use<LessonService>()
            .DraftAsync(
                month.editor,
                l.Id,
                new(
                    title,
                    level,
                    module == "Typing" && level > 1 ? (short)15 : (short)10,
                    rule,
                    blocks,
                    [topic],
                    SourceName: module == "News" ? "Bản tin EStudy" : null
                ),
                ct
            );
        var stamp = draft.Stamp;
        if (knowledge is long unit)
            stamp = await month
                .Use<KnowledgeEditor>()
                .BindAsync(
                    month.editor,
                    l.Id,
                    draft.Id,
                    stamp,
                    new(0, blocks.Length, unit, mode, "Target", error),
                    ct
                );
        await month
            .Use<LessonService>()
            .PublishAsync(month.editor, l.Id, draft.Id, stamp, ct);
        return l.Id;
    }

    internal async Task Pathway(
        string code,
        string name,
        string kind,
        byte min,
        byte max,
        PathGroupDraft[] groups,
        long? topic = null,
        VocabularyLink[]? words = null
    )
    {
        var path = await month
            .Use<LearningPathService>()
            .DraftAsync(
                month.editor,
                null,
                new(code, name, kind, min, max, groups, topic),
                ct
            );
        if (words != null)
            await month
                .Use<VocabularyPublisher>()
                .ValidateAsync(path.Id, words, true, ct);
        await month
            .Use<LearningPathService>()
            .PublishAsync(month.editor, path.PathKey, path.Id, path.Stamp, ct);
    }

    internal async Task Populate(string? workbook)
    {
        var all = new List<PathGroupDraft>();
        var grammar = new List<PathGroupDraft>();
        int index = 0;
        foreach (
            var chapter in File.ReadLines("scripts/DemoMonth/Lessons.txt")
                .Select(line => line.Split('|'))
                .GroupBy(x => x[0])
        )
        {
            month.Clock.At(0, 580 + index * 13);
            byte level = (byte)(index < 24 ? 2 : 3);
            var topic = await month
                .Use<CatalogService>()
                .CreateTopicAsync(
                    month.editor,
                    "english-" + index,
                    chapter.Key,
                    (short)(index + 1),
                    null,
                    ct
                );
            var label = chapter.First()[4];
            var unit = await month
                .Use<KnowledgeEditor>()
                .CreateAsync(month.editor, label, "Grammar", null, null, ct);
            var items = new List<PathItemDraft>();
            var quizzes = new List<PathItemDraft>();
            foreach (var row in chapter)
            {
                month.Clock.At(0, 580 + index * 13);
                var parts = row[2].Split('[', '/', ']');
                var en = parts[0] + parts[1] + parts[3];
                var mistake = parts[0] + parts[2] + parts[3];
                var prompt = parts[0] + "…" + parts[3];
                texts.Add(
                    (
                        topic.Id,
                        chapter.Key,
                        row[1],
                        en,
                        row[3],
                        label,
                        prompt,
                        parts[1],
                        parts[2]
                    )
                );
                var typing = await Publish(
                    "Typing",
                    row[1],
                    level,
                    topic.Id,
                    [
                        new(
                            "Typing",
                            en,
                            row[3],
                            Unit: "Sentence",
                            Explanation: label
                        ),
                    ],
                    knowledge: unit,
                    error: mistake
                );
                var quiz = await Publish(
                    "Grammar",
                    label + " · " + row[1],
                    level,
                    topic.Id,
                    [Quiz(prompt, parts[1], parts[2], index % 2 == 0)],
                    knowledge: unit,
                    mode: "Quiz"
                );
                var translate = await Publish(
                    "Sentence",
                    "Dịch · " + row[1],
                    level,
                    topic.Id,
                    [new("Translation", en, row[3], Unit: "Sentence")],
                    knowledge: unit,
                    mode: "ViEn",
                    error: mistake
                );
                answers[typing] = ("Typing", en, mistake, 0);
                answers[quiz] = (
                    "Quiz",
                    "",
                    "",
                    (short)(index % 2 == 0 ? 2 : 1)
                );
                answers[translate] = ("ViEn", en, mistake, 0);
                items.AddRange([new(typing), new(quiz), new(translate)]);
                quizzes.Add(new(quiz));
                index++;
            }
            all.Add(new(chapter.Key, items, level, topic.Id));
            grammar.Add(new(label, quizzes, level, topic.Id));
            await Pathway(
                "topic-" + index,
                chapter.Key,
                "Topic",
                level,
                level,
                [all.Last()],
                topic.Id
            );
            var pair = texts.TakeLast(2);
            await Publish(
                "Passage",
                chapter.Key + " · Đọc và dịch",
                level,
                topic.Id,
                [
                    new(
                        "Translation",
                        string.Join(" ", pair.Select(x => x.En)),
                        string.Join(" ", pair.Select(x => x.Vi)),
                        Unit: "Paragraph"
                    ),
                ]
            );
        }
        month.Clock.At(0, 1080);
        var school = texts[0].Topic;
        var first = await Publish(
            "Typing",
            "Buổi sáng của Mai",
            1,
            school,
            [
                new(
                    "Typing",
                    "She goes to work by bus.",
                    "Cô ấy đi làm bằng xe buýt.",
                    Unit: "Sentence",
                    Explanation: "Với she, dùng goes ở thì hiện tại đơn."
                ),
            ]
        );
        await Pathway(
            "starter",
            "Bước đầu A1",
            "Level",
            1,
            1,
            [new("Buổi sáng", [new(first)], 1)]
        );
        await Pathway(
            "everyday",
            "Giao tiếp hằng ngày · A1 tới A2",
            "Level",
            1,
            2,
            all.Take(6).ToArray()
        );
        await Pathway(
            "independent",
            "Tiếng Anh độc lập · A2 tới B1",
            "Level",
            2,
            3,
            all.Skip(6).ToArray()
        );
        await Pathway(
            "rules",
            "Ngữ pháp trong tình huống",
            "Grammar",
            2,
            3,
            grammar.ToArray()
        );
        await Pathway(
            "guided",
            "Luyện gõ theo tình huống",
            "Guided",
            2,
            3,
            all.Select(g =>
                    g with
                    {
                        Items = g
                            .Items.Where(i =>
                                answers[i.LessonId].Mode == "Typing"
                            )
                            .ToArray(),
                    }
                )
                .ToArray()
        );
        await Publish(
            "Typing",
            "Đúng giờ vào lớp",
            1,
            school,
            [
                new(
                    "Typing",
                    "book",
                    "sách",
                    await Upload(month.editor, "speech/05.wav"),
                    Unit: "Word"
                ),
                new(
                    "Typing",
                    "on time",
                    "đúng giờ",
                    await Upload(month.editor, "speech/07.wav"),
                    Unit: "Phrase"
                ),
                new(
                    "Typing",
                    "They are at school.",
                    "Họ đang ở trường.",
                    await Upload(month.editor, "speech/10.wav"),
                    Unit: "Sentence"
                ),
            ]
        );
        foreach (
            var (file, title, prompt, yes, no) in new[]
            {
                (
                    "school-intro",
                    "Chào bạn mới",
                    "What do we learn every day?",
                    "English",
                    "French"
                ),
                (
                    "cafe",
                    "Ở quán cà phê",
                    "What can you order at a café?",
                    "A coffee",
                    "A bicycle"
                ),
                (
                    "work",
                    "Ngày đầu đi làm",
                    "Who works with you?",
                    "A colleague",
                    "A passenger"
                ),
                (
                    "greetings",
                    "Lời chào",
                    "How do you greet a friend?",
                    "Hello",
                    "Goodbye"
                ),
            }
        )
        {
            var video = await Upload(month.editor, file + ".mp4");
            await Publish(
                "Video",
                title,
                1,
                school,
                [
                    new("Video", AssetId: video, Required: false),
                    Quiz(prompt, yes, no),
                ]
            );
        }
        await Publish(
            "News",
            "Thư viện mở cửa",
            1,
            school,
            [
                new(
                    "Translation",
                    "The library opens today.",
                    "Thư viện mở cửa hôm nay.",
                    Unit: "Sentence"
                ),
                new(
                    "Translation",
                    "Students can borrow books.",
                    "Học sinh có thể mượn sách.",
                    Unit: "Sentence"
                ),
            ]
        );
        await Publish(
            "News",
            "Ngày hội trồng cây",
            2,
            texts[^1].Topic,
            [
                new(
                    "Translation",
                    "Students planted fifty trees on Sunday.",
                    "Học sinh trồng năm mươi cây vào Chủ nhật.",
                    Unit: "Sentence"
                ),
            ]
        );
        var sounds = await month
            .Db.Database.SqlQueryRaw<SoundSample>(
                "SELECT s.Id, s.AudioId, s.ExampleSenseId AS SenseId,e.Headword, w.MeaningVi FROM lex.Sounds s JOIN lex.Senses w ON w.Id=s.ExampleSenseId JOIN lex.Entries e ON e.Id=w.EntryId WHERE s.Accent='US' ORDER BY s.GridCol"
            )
            .ToArrayAsync();
        senses.AddRange(sounds.Select(s => s.SenseId));
        await Publish(
            "Pronounce",
            "Phân biệt ship và sheep",
            1,
            school,
            sounds
                .Select(s => new BlockDraft(
                    "Sound",
                    s.Headword,
                    AssetId: s.AudioId,
                    SoundId: s.Id,
                    Required: false
                ))
                .ToArray(),
            "SelfPaced"
        );
        await Publish(
            "Vocab",
            "Ship và sheep",
            1,
            school,
            [
                .. sounds.Select(s => new BlockDraft(
                    "Card",
                    s.Headword,
                    s.MeaningVi,
                    SenseId: s.SenseId
                )),
                Quiz("Which one is an animal?", "sheep", "ship"),
            ],
            "CardsOrQuiz"
        );
        if (workbook != null)
            await Oxford(workbook);
    }

    private async Task Oxford(string file)
    {
        month.Clock.At(0, 1130);
        var topic = await month
            .Use<CatalogService>()
            .CreateTopicAsync(
                month.editor,
                "oxford",
                "Từ vựng thông dụng",
                91,
                null,
                ct
            );
        await using var stream = File.OpenRead(file);
        var batch = await month
            .Use<VocabularyPublisher>()
            .ImportAsync("Oxford5000", stream, ct);
        var preview = await month
            .Use<VocabularyPublisher>()
            .ReviewAsync(batch, "", "", ct);
        var summary = await month
            .Use<VocabularyPublisher>()
            .ApproveReadyAsync(
                month.editor,
                batch,
                topic.Id,
                "",
                "",
                preview.Stamp,
                ct
            );
        Console.WriteLine(
            $"Oxford #{batch}: {summary.Approved}/{preview.Rows.Count} approved"
        );
        var rows = await month
            .Db.Database.SqlQuery<WordSample>(
                $"""
                SELECT DISTINCT i.WordId, i.Level, e.Headword, s.Id AS SenseId, s.MeaningVi
                FROM lex.ImportRows i JOIN lex.Entries e ON e.Id=i.WordId JOIN lex.Senses s ON s.EntryId=e.Id AND s.SenseNo=1
                WHERE i.Batch={batch} AND i.State='Approved' ORDER BY i.Level,e.Headword
                """
            )
            .ToListAsync();
        var groups = new List<PathGroupDraft>();
        var links = new List<VocabularyLink>();
        foreach (var group in rows.GroupBy(w => w.Level))
        {
            var level = (byte)(
                Array.IndexOf(
                    new[] { "A1", "A2", "B1", "B2", "C1", "C2" },
                    group.Key
                ) + 1
            );
            var items = new List<PathItemDraft>();
            foreach (
                var chunk in group
                    .OrderBy(_ => month.random.Next())
                    .Take(80)
                    .Chunk(10)
            )
            {
                var lesson = await Publish(
                    "Vocab",
                    group.Key
                        + " · "
                        + chunk[0].Headword
                        + " & "
                        + chunk[^1].Headword,
                    level,
                    topic.Id,
                    chunk
                        .Select(s => new BlockDraft(
                            "Card",
                            s.Headword,
                            s.MeaningVi,
                            SenseId: s.SenseId
                        ))
                        .ToArray(),
                    "CardsOrQuiz"
                );
                items.Add(new(lesson));
                links.AddRange(
                    chunk.Select(s => new VocabularyLink(
                        s.WordId,
                        s.Level,
                        [topic.Id],
                        [lesson]
                    ))
                );
                senses.AddRange(chunk.Select(s => s.SenseId));
            }
            groups.Add(
                new(group.Key + " · Từ thường gặp", items, level, topic.Id)
            );
        }
        await Pathway(
            "oxford-sample",
            "Oxford 5000 · Bộ thẻ chọn lọc",
            "Vocabulary",
            1,
            5,
            groups.ToArray(),
            null,
            links.ToArray()
        );
    }
}
