using EStudy.Application.Catalog;
using static V2Call;

internal static class EditorialEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listPathDrafts", async c =>
        {
            if (
                c.Command.User.AccountKind != "Admin"
                || !c.Command.User.Permissions.Any(p =>
                    p is "selfstudy.edit" or "selfstudy.publish"
                )
            )
                throw Missing();
            var store = c.Get<ILearningPathStore>();
            var (page, nextCursor) = c.Slice(await store.DraftsAsync(c.Ct));
            var result = new List<object>();
            foreach (var p in page)
            {
                var groups = await store.GroupsAsync(p.Id, c.Ct);
                var items = await store.ItemsAsync(p.Id, c.Ct);
                var links = await c.Get<IVocabularyQueries>()
                    .LinksAsync(p.Id, c.Ct);
                result.Add(
                    new
                    {
                        pathId = Str(p.Id),
                        p.Title,
                        p.Kind,
                        p.PathKey,
                        p.Code,
                        p.Stamp,
                        p.VersionNo,
                        minLevel = Level(p.MinLevel),
                        maxLevel = Level(p.MaxLevel),
                        topicId = Str(p.TopicId),
                        extendsPathId = Str(p.ExtendsPathId),
                        p.Accent,
                        groups = groups.Select(g => new
                        {
                            g.Title,
                            topicId = Str(g.TopicId),
                            cefr = g.Cefr.HasValue ? Level(g.Cefr.Value) : null,
                            g.Skill,
                            items = items
                                .Where(i => i.GroupId == g.Id)
                                .Select(i => new
                                {
                                    lessonId = Str(i.LessonId),
                                    i.DayHint,
                                }),
                        }),
                        vocabulary = links.Select(l => new
                        {
                            wordId = Str(l.WordId),
                            l.Level,
                            topicIds = l.Topics.Select(x => Str(x)),
                            lessonIds = l.Lessons.Select(x => Str(x)),
                        }),
                    }
                );
            }
            return new { items = result, nextCursor };
        });
        V2Call.Map(api, "listTeacherTopics", async c => new
        {
            items = (
                await c.Get<ILibraryQueries>().TopicsAsync(null, c.Ct)
            ).Select(t => new { topicId = Str(t.Id), title = t.Name }),
        });
        V2Call.Map(api, "listVocabularyImports", async c => new
        {
            items = (
                await c.Get<IVocabularyQueries>().RecentAsync(c.Ct)
            ).Select(b => new
            {
                importId = Str(b.Id),
                b.Collection,
                b.TotalRows,
                b.PendingRows,
            }),
        });
        V2Call.Map(api, "listEditorialTopics", async c => new
        {
            items = (
                await c.Get<ILibraryQueries>().TopicsAsync(null, c.Ct)
            ).Select(t => new { topicId = Str(t.Id), title = t.Name }),
        });
    }
}
