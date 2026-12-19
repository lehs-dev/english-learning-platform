using EStudy.Application.Catalog;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Learning.Knowledge;
using Microsoft.EntityFrameworkCore;

internal sealed class AdvancedCurriculum(Month month)
{
    // Preserve attempts and the published A1 revision. Only disambiguate the original
    // duplicate from this seed, with its original topic and knowledge mapping.
    private async Task RenameOriginal(CancellationToken ct)
    {
        var original = await month
            .Db.Database.SqlQuery<OriginalLesson>(
                $"""
                SELECT v.LessonId, v.Id AS VersionId, t.TopicId, k.UnitId, k.ErrorPattern
                FROM catalog.LessonVersions v
                JOIN catalog.Lessons l ON l.Id=v.LessonId
                JOIN catalog.Blocks b ON b.VersionId=v.Id
                JOIN catalog.BlockKnowledge k ON k.BlockId=b.Id AND k.Mode='Typing' AND k.Relation='Target'
                JOIN catalog.VersionTopics t ON t.VersionId=v.Id
                JOIN catalog.Topics topic ON topic.Id=t.TopicId AND topic.Slug='english-0'
                WHERE v.CreatedBy={month.editor} AND v.VersionNo=1 AND v.State='Live' AND v.Cefr=2
                  AND v.Title=N'Buổi sáng của Mai' AND l.Module='Typing' AND l.ClassId IS NULL
                  AND b.TextEn='She goes to work by bus.' AND b.TextVi=N'Cô ấy đi làm bằng xe buýt.'
                  AND NOT EXISTS(SELECT 1 FROM catalog.LessonVersions d WHERE d.LessonId=l.Id AND d.Id<>v.Id)
                """
            )
            .ToListAsync(ct);
        if (original.Count != 1)
            return;
        var row = original.Single();
        var preview = await month
            .Use<LessonService>()
            .PreviewAsync(month.editor, row.LessonId, row.VersionId, ct);
        if (preview.Parts.Count != 1)
            return;
        var block = preview.Parts.Single().Block;
        var draft = await month
            .Use<LessonService>()
            .DraftAsync(
                month.editor,
                row.LessonId,
                new(
                    "Đi làm bằng xe buýt",
                    2,
                    preview.Version.Minutes,
                    preview.Version.CompletionRule,
                    [
                        new(
                            "Typing",
                            block.TextEn,
                            block.TextVi,
                            Unit: block.Unit,
                            Explanation: block.Explanation
                        ),
                    ],
                    [row.TopicId]
                ),
                ct
            );
        var stamp = await month
            .Use<KnowledgeEditor>()
            .BindAsync(
                month.editor,
                row.LessonId,
                draft.Id,
                draft.Stamp,
                new(0, 1, row.UnitId, "Typing", "Target", row.ErrorPattern),
                ct
            );
        await month
            .Use<LessonService>()
            .PublishAsync(month.editor, row.LessonId, draft.Id, stamp, ct);
    }

    public async Task Add()
    {
        var ct = CancellationToken.None;
        var library = new LearningContent(month);
        await RenameOriginal(ct);
        var paths = await month.Use<IPlanningStore>().PublishedAsync(ct);
        if (paths.Any(p => p.Code == "month-c2"))
            return;
        var groups = new List<PathGroupDraft>();
        var store = month.Use<ILearningPathStore>();
        foreach (var code in new[] { "starter", "everyday", "independent" })
        {
            var path = paths.Single(p => p.Code == code && p.Kind == "Level");
            var items = await store.ItemsAsync(path.Id, ct);
            foreach (
                var group in (await store.GroupsAsync(path.Id, ct)).OrderBy(g =>
                    g.SortNo
                )
            )
                groups.Add(
                    new(
                        group.Title,
                        items
                            .Where(i => i.GroupId == group.Id)
                            .OrderBy(i => i.SortNo)
                            .Select(i => new PathItemDraft(
                                i.LessonId,
                                i.DayHint
                            ))
                            .ToArray(),
                        group.Cefr,
                        group.TopicId,
                        group.Skill
                    )
                );
            if (code == "everyday")
                await library.Pathway(
                    "month-a2",
                    "Từ nhập môn đến A2",
                    "Level",
                    1,
                    2,
                    groups.ToArray()
                );
            if (code == "independent")
                await library.Pathway(
                    "month-b1",
                    "Từ nhập môn đến B1",
                    "Level",
                    1,
                    3,
                    groups.ToArray()
                );
        }
        foreach (
            var chapter in File.ReadLines("scripts/DemoMonth/Advanced.txt")
                .Select(x => x.Split('|'))
                .GroupBy(x => x[0])
        )
        {
            byte level = chapter.Key switch
            {
                "B2" => 4,
                "C1" => 5,
                "C2" => 6,
                _ => throw new InvalidDataException(),
            };
            var name = chapter.First()[1];
            var slug = chapter.Key.ToLowerInvariant();
            var topic = await month
                .Use<CatalogService>()
                .CreateTopicAsync(
                    month.editor,
                    "advanced-" + slug,
                    name,
                    (short)(100 + level),
                    null,
                    ct
                );
            var items = new List<PathItemDraft>();
            foreach (var row in chapter)
            {
                var parts = row[3].Split('[', '/', ']');
                var en = parts[0] + parts[1] + parts[3];
                var prompt = parts[0] + "…" + parts[3];
                items.Add(
                    new(
                        await library.Publish(
                            "Typing",
                            row[2],
                            level,
                            topic.Id,
                            [
                                new(
                                    "Typing",
                                    en,
                                    row[4],
                                    Unit: "Sentence",
                                    Explanation: row[5]
                                ),
                            ]
                        )
                    )
                );
                items.Add(
                    new(
                        await library.Publish(
                            "Grammar",
                            "Cấu trúc · " + row[2],
                            level,
                            topic.Id,
                            [
                                LearningContent.Quiz(
                                    prompt,
                                    parts[1],
                                    parts[2],
                                    items.Count % 2 == 1
                                ) with
                                {
                                    Explanation = row[5],
                                },
                            ]
                        )
                    )
                );
                items.Add(
                    new(
                        await library.Publish(
                            "Sentence",
                            "Dịch · " + row[2],
                            level,
                            topic.Id,
                            [
                                new(
                                    "Translation",
                                    en,
                                    row[4],
                                    Unit: "Sentence",
                                    Explanation: row[5]
                                ),
                            ]
                        )
                    )
                );
            }
            groups.Add(new(chapter.Key + " · " + name, items, level, topic.Id));
            await library.Pathway(
                "month-" + slug,
                "Lộ trình đến " + chapter.Key,
                "Level",
                1,
                level,
                groups.ToArray()
            );
        }
    }
}
