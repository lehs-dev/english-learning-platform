using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class SectionChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        ClassroomFixture room,
        CancellationToken ct
    )
    {
        var classes = app.GetRequiredService<ClassroomService>();
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var member = users.Friend;
        var author = users.Teacher;
        var db = app.GetRequiredService<PlatformDbContext>();
        var directory = app.GetRequiredService<ClassroomDirectory>();
        var comments = app.GetRequiredService<LessonCommentService>();
        var catalog = app.GetRequiredService<CatalogService>();
        var video = await catalog.RegisterAssetAsync(
            author,
            "Video",
            "private/skip.mp4",
            null,
            null,
            null,
            ct,
            true
        );
        await catalog.CompleteUploadAsync(author, video.Id, ct);
        var days = await db.Set<LearningDay>().CountAsync();
        var events = await db.Set<XpAward>().CountAsync();
        var tasks = await db.Set<StudyTask>()
            .CountAsync(x => x.CompletedAttemptId.HasValue);
        var section = await classes.AddSectionAsync(
            author,
            room.ClassId,
            "Unit two",
            2,
            ct
        );

        async Task<long> AddAsync(int position)
        {
            var lesson = await lessons.CreateAsync(
                author,
                "Class",
                room.ClassId,
                position,
                section.SectionKey,
                ct
            );
            var draft = await lessons.DraftAsync(
                author,
                lesson.Id,
                room.Draft with
                {
                    Blocks =
                    [
                        new("Video", AssetId: video.Id, Required: false),
                        new("Text", "Document", Required: false),
                        room.Draft.Blocks.Single(b => b.Kind == "Quiz") with
                        {
                            Required = false,
                        },
                    ],
                },
                ct
            );
            await lessons.PublishAsync(
                author,
                lesson.Id,
                draft.Id,
                draft.Stamp,
                ct
            );
            return lesson.Id;
        }

        var middle = await AddAsync(2);
        var last = await AddAsync(3);
        var start = await attempts.StartAsync(
            member,
            new(last, Guid.NewGuid()),
            ct
        );
        var comment = await comments.WriteAsync(
            member,
            room.ClassId,
            last,
            "Question about the last lesson",
            null,
            ct
        );
        var view = await attempts.ReadAsync(member, start.AttemptId, ct);
        Check(
            view.Attempt is { State: "Active", CanComplete: true }
                && view.Blocks.All(b => !b.Done && !b.Required)
                && (
                    await directory.CommentsAsync(
                        member,
                        room.ClassId,
                        last,
                        false,
                        ct
                    )
                )
                    .Single()
                    .Id == comment.Id
                && (await directory.ProgressAsync(member, room.ClassId, ct))
                    is { Total: 3, Completed: 0 }
                && await attempts.ResolveAttemptMediaAsync(
                    member,
                    start.AttemptId,
                    video.Id,
                    ct
                ) == video.Location,
            "open, discuss and access media on the last lesson before completing the first"
        );
        var jump = await attempts.ApplyAsync(
            member,
            new(
                start.AttemptId,
                "jump",
                "Navigate",
                start.Stamp,
                view.Blocks.Last().BlockId
            ),
            ct
        );
        Check(
            jump.State == "Active"
                && jump.CursorNo == view.Blocks.Last().SortNo
                && (await directory.ProgressAsync(member, room.ClassId, ct))
                    .Latest
                    ?.CursorNo == jump.CursorNo,
            "jump to the last quiz records a cursor, without completing the lesson"
        );
        var end = new AttemptCommand(
            start.AttemptId,
            "skip",
            "Complete",
            jump.Stamp
        );
        await using var parallel = app.CreateAsyncScope();
        var other =
            parallel.ServiceProvider.GetRequiredService<AttemptService>();
        var replies = await Task.WhenAll(
            attempts.ApplyAsync(member, end, ct),
            other.ApplyAsync(
                member,
                end with
                {
                    RequestKey = "other-device",
                },
                ct
            )
        );
        var skipped = await attempts.ReadAsync(member, start.AttemptId, ct);
        var progress = await directory.ProgressAsync(member, room.ClassId, ct);
        Check(
            replies.All(r =>
                r.State == "Completed" && r.XpAwarded == 0 && r.ScorePct == null
            )
                && skipped.EndedAt.HasValue
                && skipped.Blocks.All(b => !b.Done)
                && !await db.Set<BlockResult>()
                    .AnyAsync(b => b.AttemptId == start.AttemptId)
                && progress.Completed == 1
                && progress.Latest?.LessonId == last
                && progress.Percent == 33.33m,
            "manual completion on two devices skips all blocks and records exactly one completed lesson"
        );
        var replay = await attempts.StartAsync(
            member,
            new(last, Guid.NewGuid()),
            ct
        );
        var question = view.Blocks.Last();
        var answered = await attempts.ApplyAsync(
            member,
            new(
                replay.AttemptId,
                "perfect",
                "Answer",
                replay.Stamp,
                question.BlockId,
                1
            ),
            ct
        );
        var perfect = await attempts.ApplyAsync(
            member,
            new(replay.AttemptId, "perfect-end", "Complete", answered.Stamp),
            ct
        );
        Check(
            answered.IsCorrect == true
                && answered.Feedback == "Add s"
                && perfect.ScorePct == null
                && perfect.XpAwarded == 0
                && (
                    await directory.ProgressAsync(member, room.ClassId, ct)
                ).Completed == 1,
            "all correct quiz answers and replay give feedback without grades, extra credit or XP"
        );
        var next = await attempts.StartAsync(
            member,
            new(middle, Guid.NewGuid()),
            ct
        );
        var seek = await attempts.ApplyAsync(
            member,
            new(
                next.AttemptId,
                "seek",
                "Progress",
                next.Stamp,
                (await attempts.ReadAsync(member, next.AttemptId, ct))
                    .Blocks.First()
                    .BlockId,
                PositionMs: 24000
            ),
            ct
        );
        var first = await attempts.ReadAsync(member, room.AttemptId, ct);
        var one = await attempts.ApplyAsync(
            member,
            new(room.AttemptId, "end-first", "Complete", first.Attempt.Stamp),
            ct
        );
        var two = await attempts.ApplyAsync(
            member,
            new(next.AttemptId, "end-middle", "Complete", seek.Stamp),
            ct
        );
        var full = await directory.ProgressAsync(member, room.ClassId, ct);
        Check(
            one.XpAwarded == 0
                && two.XpAwarded == 0
                && full is { Total: 3, Completed: 3, Percent: 100 }
                && full.Lessons.All(l =>
                    l.FirstCompletedAt?.Kind == DateTimeKind.Utc
                )
                && await db.Set<XpAward>().CountAsync() == events
                && await db.Set<LearningDay>().CountAsync() == days
                && await db.Set<StudyTask>()
                    .CountAsync(x => x.CompletedAttemptId.HasValue) == tasks,
            "seek freely, complete the section and class without XP, streak or plan changes"
        );
    }
}
