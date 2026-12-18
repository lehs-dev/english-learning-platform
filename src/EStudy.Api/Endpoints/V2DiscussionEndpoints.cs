using EStudy.Application.Classroom;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Classroom;
using static V2Call;

internal static class V2DiscussionEndpoints
{
    private static long Class(V2Call c) => c.Id("classId");

    private static long Lesson(V2Call c) => c.Id("lessonId");

    private static Task<LessonComment?> Item(V2Call c, long id) =>
        c.Get<ILessonCommentStore>().FindAsync(Lesson(c), id, c.Ct);

    private static Task<IReadOnlyList<CommentView>> Read(V2Call c) =>
        c.Get<ClassroomDirectory>()
            .CommentsAsync(
                c.Actor,
                Class(c),
                Lesson(c),
                c.Command.User.Permissions.Contains("comment.moderate.all"),
                c.Ct
            );

    private static async Task<object> Row(V2Call c, LessonComment item)
    {
        var profile = await c.Get<IProfileStore>()
            .AccountAsync(item.AuthorId, c.Ct)
            ?? throw Missing();
        var rights = c.Command.User.Permissions;
        var moderator =
            rights.Contains("comment.moderate.all")
            || rights.Contains("comment.moderate.own")
                && (
                    await c.Get<IClassroomStore>().FindAsync(Class(c), c.Ct)
                )?.TeacherId == c.Actor;
        var actions = new List<string>();
        if (item.State == "Visible")
        {
            if (rights.Contains("comment.write"))
                actions.Add("Reply");
            if (item.AuthorId == c.Actor)
                actions.AddRange(["Edit", "Delete"]);
            if (moderator)
                actions.Add("Hide");
        }
        return new
        {
            commentId = Str(item.Id),
            parentId = Str(item.ParentId),
            item.AuthorId,
            authorName = profile.DisplayName,
            body = item.State == "Visible"
            || item.State == "Hidden" && moderator
                ? item.Body
                : null,
            isQuestion = (
                await c.Get<IEnrollmentQueries>().QuestionsAsync(Class(c), c.Ct)
            ).Contains(item.Id),
            state = item.State == "Removed" ? "Deleted" : item.State,
            createdAt = Utc(item.CreatedAt),
            editedAt = Utc(item.EditedAt),
            allowedActions = actions,
            item.Stamp,
        };
    }

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listComments", async c =>
        {
            var (rows, nextCursor) = c.Slice(await Read(c));
            var items = new List<object>();
            foreach (var row in rows)
                items.Add(
                    await Row(c, await Item(c, row.Id) ?? throw Missing())
                );
            return new { items, nextCursor };
        });
        V2Call.Map(
            api,
            "postComment",
            async c =>
            {
                var comment = await c.Get<LessonCommentService>()
                    .WriteAsync(
                        c.Actor,
                        Class(c),
                        Lesson(c),
                        c.Text("body"),
                        c.Ref("parentId"),
                        c.Ct
                    );
                if (c.Flag("isQuestion") == true)
                    await c.Get<IEnrollmentQueries>()
                        .MarkAsync(comment.Id, c.Ct);
                c.Status = 201;
                return await Row(c, comment);
            },
            (c, _) => Read(c)
        );
        V2Call.Map(
            api,
            "hideComment",
            async c =>
            {
                var id = c.Id("commentId");
                await c.Get<LessonCommentService>()
                    .HideAsync(
                        c.Actor,
                        Class(c),
                        Lesson(c),
                        id,
                        c.Stamp,
                        c.Text("reason"),
                        c.Ct
                    );
                return await Row(c, await Item(c, id) ?? throw Missing());
            },
            (c, _) => Read(c)
        );
        V2Call.Map(
            api,
            "editComment",
            c => Revise(c, false),
            (c, _) => Read(c)
        );
        V2Call.Map(
            api,
            "deleteComment",
            c => Revise(c, true),
            (c, _) => Read(c)
        );
        V2Call.Map(api, "getTeacherDashboard", async c =>
        {
            var store = c.Get<IEnrollmentQueries>();
            var classes = new List<object>();
            var unanswered = new List<object>();
            var members = new HashSet<Guid>();
            foreach (var room in await store.OwnedAsync(c.Actor, c.Ct))
            {
                var roster = await c.Get<ClassroomDirectory>()
                    .RosterAsync(c.Actor, room.Id, c.Ct);
                var lessons = await c.Get<IClassroomQueries>()
                    .ProgressAsync(Guid.Empty, room.Id, c.Ct);
                var assignedLessons = lessons.Count * roster.Count;
                var completedLessons = 0;
                foreach (var member in roster)
                {
                    members.Add(member.LearnerId);
                    var activity = await store.ActivityAsync(
                        member.LearnerId,
                        room.Id,
                        c.Ct
                    );
                    completedLessons += lessons.Count(l =>
                        activity.Any(x =>
                            x.LessonId == l.LessonId && x.CompletedAt != null
                        )
                    );
                }
                var questions = await store.QuestionsAsync(room.Id, c.Ct);
                var before = unanswered.Count;
                foreach (var lesson in lessons)
                {
                    var comments = await c.Get<IClassroomQueries>()
                        .CommentsAsync(room.Id, lesson.LessonId, false, c.Ct);
                    foreach (
                        var q in comments.Where(x =>
                            x.State == "Visible"
                            && questions.Contains(x.Id)
                            && !comments.Any(r =>
                                r.State == "Visible"
                                && r.ParentId == x.Id
                                && r.AuthorId == c.Actor
                            )
                        )
                    )
                        unanswered.Add(
                            new
                            {
                                classId = Str(room.Id),
                                lessonId = Str(lesson.LessonId),
                                commentId = Str(q.Id),
                                createdAt = Utc(q.CreatedAt),
                            }
                        );
                }
                classes.Add(
                    new
                    {
                        classId = Str(room.Id),
                        room.Title,
                        effectiveState = room.EffectiveState(
                            await c.Get<IClassroomStore>()
                                .CurrentAsync(room.Id, c.Ct),
                            true
                        ),
                        learnerCount = roster.Count,
                        completedLessons,
                        assignedLessons,
                        progressPct = assignedLessons == 0
                            ? 0
                            : Math.Round(
                                100m * completedLessons / assignedLessons,
                                2
                            ),
                        unansweredCount = unanswered.Count - before,
                    }
                );
            }
            return new
            {
                classCount = classes.Count,
                learnerCount = members.Count,
                unansweredCount = unanswered.Count,
                classes,
                unanswered,
            };
        });
    }

    private static async Task<object?> Revise(V2Call c, bool delete)
    {
        await Read(c);
        var item = await Item(c, c.Id("commentId")) ?? throw Missing();
        if (item.ClassId != Class(c) || item.AuthorId != c.Actor)
            throw Missing();
        if (delete)
            c.RequireMatch(item.Stamp);
        await c.Get<LessonCommentService>()
            .ReviseAsync(
                c.Actor,
                Class(c),
                Lesson(c),
                item.Id,
                delete ? null : c.Text("body"),
                delete ? item.Stamp : c.Stamp,
                c.Ct
            );
        if (delete)
        {
            c.Status = 204;
            return null;
        }
        return await Row(c, item);
    }
}
