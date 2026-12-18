using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Classroom;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class ClassroomChecks
{
    internal static async Task<ClassroomFixture> RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        CancellationToken ct
    )
    {
        var admin = users.Admin;
        var teacher = users.Teacher;
        var learner = users.Learner;
        var friend = users.Friend;
        var db = app.GetRequiredService<PlatformDbContext>();

        var accounts = app.GetRequiredService<AccountService>();
        var catalog = app.GetRequiredService<CatalogService>();
        var classes = app.GetRequiredService<ClassroomService>();
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var plans = app.GetRequiredService<PlanningService>();
        var topic = await catalog.CreateTopicAsync(
            admin,
            "basics",
            "Basics",
            1,
            null,
            ct
        );
        var classroom = await classes.CreateAsync(
            teacher,
            topic.Id,
            "English",
            "Getting started",
            1,
            3,
            ct
        );
        var section = await classes.AddSectionAsync(
            teacher,
            classroom.Id,
            "Unit one",
            1,
            ct
        );
        var lesson = await lessons.CreateAsync(
            teacher,
            "Class",
            classroom.Id,
            1,
            section.SectionKey,
            ct
        );
        BlockDraft quiz = new(
            "Quiz",
            "Select the plural",
            Choices: [new("cats", true), new("cat", false)],
            Hint: "More than one",
            Explanation: "Add s"
        );
        var recording = await catalog.RegisterAssetAsync(
            teacher,
            "Audio",
            "private/teacher.wav",
            null,
            null,
            1000,
            ct,
            true
        );
        await catalog.CompleteUploadAsync(teacher, recording.Id, ct);
        LessonDraft content = new(
            "Unit one",
            1,
            5,
            "Manual",
            [
                new("Text", "Cats"),
                quiz,
                new("Audio", AssetId: recording.Id, Required: false),
            ],
            [topic.Id]
        );
        var draft = await lessons.DraftAsync(teacher, lesson.Id, content, ct);
        await Denied(
            () =>
                lessons.PublishAsync(
                    teacher,
                    lesson.Id,
                    draft.Id,
                    draft.Stamp,
                    ct
                ),
            "class.not_approved"
        );
        var directory = app.GetRequiredService<ClassroomDirectory>();
        var round = await classes.SubmitAsync(
            teacher,
            classroom.Id,
            classroom.Stamp,
            ct
        );
        Check(
            (await directory.PendingAsync(admin, ct)).Single().Id == round.Id,
            "class approval queue"
        );
        await classes.DecideAsync(
            admin,
            classroom.Id,
            round.Id,
            round.Stamp,
            false,
            "Adjust title",
            ct
        );
        var next = await classes.SubmitAsync(
            teacher,
            classroom.Id,
            classroom.Stamp,
            ct
        );
        var approved = await classes.DecideAsync(
            admin,
            classroom.Id,
            next.Id,
            next.Stamp,
            true,
            null,
            ct
        );
        Check(
            approved.RoundNo == 2
                && approved.Outcome == "Approved"
                && await db.Set<ClassReview>().CountAsync(r => r.IsCurrent)
                    == 1,
            "return, resubmit and approve once"
        );
        var live = await lessons.PublishAsync(
            teacher,
            lesson.Id,
            draft.Id,
            draft.Stamp,
            ct
        );
        var opened = await classes.SetGateAsync(
            teacher,
            classroom.Id,
            classroom.Stamp,
            "Open",
            ct
        );
        var matches = await directory.FindAsync(
            teacher,
            topic.Id,
            2,
            "Eng",
            0,
            1,
            ct
        );
        Check(
            matches.Single().ClassId == classroom.Id
                && (
                    await directory.FindAsync(
                        teacher,
                        topic.Id,
                        2,
                        "Eng",
                        classroom.Id,
                        1,
                        ct
                    )
                ).Count == 0
                && (
                    await directory.FindAsync(
                        teacher,
                        topic.Id,
                        4,
                        "Eng",
                        0,
                        1,
                        ct
                    )
                ).Count == 0,
            "class directory filters and exclusive cursor"
        );
        var joined = await classes.JoinAsync(learner, classroom.Id, ct);
        await classes.JoinAsync(friend, classroom.Id, ct);
        Check(
            (await directory.TeachersAsync(ct)).Single().OpenClasses == 1
                && (await directory.OpenClassesAsync(null, ct)).Single()
                    is { Learners: 2, Lessons: 1, Questions: 1 }
                && (
                    await directory.RosterAsync(teacher, classroom.Id, ct)
                ).Count == 2
                && (await directory.ReviewsAsync(admin, classroom.Id, ct)).Count
                    == 2,
            "public cards, roster and class review history"
        );
        await Denied(
            () => directory.RosterAsync(friend, classroom.Id, ct),
            "platform.forbidden"
        );
        var removed = await classes.ModerateAsync(
            teacher,
            classroom.Id,
            learner,
            joined.Stamp,
            false,
            "Test removal",
            ct
        );
        await Denied(
            () => classes.JoinAsync(learner, classroom.Id, ct),
            "class.join_conflict"
        );
        await classes.ModerateAsync(
            teacher,
            classroom.Id,
            learner,
            removed.Stamp,
            true,
            "Restored",
            ct
        );
        joined = await classes.JoinAsync(learner, classroom.Id, ct);
        var closed = await classes.SetGateAsync(
            teacher,
            classroom.Id,
            opened.Stamp,
            "Closed",
            ct
        );
        var first = await attempts.StartAsync(
            learner,
            new(lesson.Id, Guid.NewGuid()),
            ct
        );
        await Denied(
            () => attempts.ReadAsync(friend, first.AttemptId, ct),
            "content.not_found"
        );
        await Denied(
            () => lessons.DraftAsync(friend, lesson.Id, content, ct),
            "platform.forbidden"
        );
        var hidden = await classes.SetHiddenAsync(
            admin,
            classroom.Id,
            closed.Stamp,
            true,
            "Review",
            ct
        );
        await Denied(
            () =>
                classes.SetGateAsync(
                    teacher,
                    classroom.Id,
                    hidden.Stamp,
                    "Open",
                    ct
                ),
            "class.gate_conflict"
        );
        await Denied(
            () => attempts.ReadAsync(learner, first.AttemptId, ct),
            "content.not_found"
        );
        Check(
            (await lessons.PreviewAsync(admin, lesson.Id, live.Id, ct))
                .Version
                .Id == live.Id,
            "admin can inspect hidden class content"
        );
        await classes.SetHiddenAsync(
            admin,
            classroom.Id,
            hidden.Stamp,
            false,
            "Resolved",
            ct
        );
        var secondDraft = await lessons.DraftAsync(
            admin,
            lesson.Id,
            content with
            {
                Title = "Revised",
            },
            ct
        );
        var previousStamp = secondDraft.Stamp;
        secondDraft = await lessons.EditDraftAsync(
            admin,
            lesson.Id,
            secondDraft.Id,
            previousStamp,
            content with
            {
                Title = "Revised",
                Blocks = [new BlockDraft("Text", "Edited"), quiz],
            },
            ct
        );
        Check(
            !previousStamp.SequenceEqual(secondDraft.Stamp),
            "editing blocks alone advances the draft stamp"
        );
        await Denied(
            () =>
                lessons.EditDraftAsync(
                    admin,
                    lesson.Id,
                    secondDraft.Id,
                    previousStamp,
                    content,
                    ct
                ),
            "platform.stale_revision"
        );
        var preview = await lessons.PreviewAsync(
            admin,
            lesson.Id,
            secondDraft.Id,
            ct
        );
        var second = await lessons.PublishAsync(
            admin,
            lesson.Id,
            secondDraft.Id,
            secondDraft.Stamp,
            ct
        );
        var other = await attempts.StartAsync(
            friend,
            new(lesson.Id, Guid.NewGuid()),
            ct
        );
        var view = await attempts.ReadAsync(learner, first.AttemptId, ct);
        Check(
            first.VersionId == live.Id
                && other.VersionId == second.Id
                && view.Title == content.Title
                && preview.Version.Id == second.Id
                && preview.Parts[0].Block.TextEn == "Edited",
            "teacher publishes and admin revises without another class review, old attempt pinned"
        );
        var comments = app.GetRequiredService<LessonCommentService>();
        var comment = await comments.WriteAsync(
            learner,
            classroom.Id,
            lesson.Id,
            "Question",
            null,
            ct
        );
        var reply = await comments.WriteAsync(
            teacher,
            classroom.Id,
            lesson.Id,
            "Reply",
            comment.Id,
            ct
        );
        await comments.HideAsync(
            admin,
            classroom.Id,
            lesson.Id,
            comment.Id,
            comment.Stamp,
            "Duplicate",
            ct
        );
        Check(
            reply.ParentId == comment.Id
                && await db.Set<LessonComment>().CountAsync() == 2,
            "comment thread retained"
        );
        var thread = await directory.CommentsAsync(
            learner,
            classroom.Id,
            lesson.Id,
            false,
            ct
        );
        Check(
            thread[0].Body == null
                && thread[1].ParentId == thread[0].Id
                && (
                    await directory.CommentsAsync(
                        admin,
                        classroom.Id,
                        lesson.Id,
                        true,
                        ct
                    )
                )[0].Body == "Question",
            "redacted discussion preserves thread and moderator access"
        );
        Check(
            await attempts.ResolveAttemptMediaAsync(
                learner,
                first.AttemptId,
                recording.Id,
                ct
            ) == recording.Location,
            "teacher published media without separate admin approval"
        );
        var question = view.Blocks.Single(b => b.Kind == "Quiz");
        var answer = await attempts.ApplyAsync(
            learner,
            new(
                first.AttemptId,
                "answer",
                "Answer",
                first.Stamp,
                question.BlockId,
                2
            ),
            ct
        );
        var complete = new AttemptCommand(
            first.AttemptId,
            "submit",
            "Complete",
            answer.Stamp
        );
        var done = await attempts.ApplyAsync(learner, complete, ct);
        Check(
            answer.IsCorrect == false
                && answer.Feedback == "Add s"
                && done.State == "Completed"
                && done.ScorePct == null
                && done.XpAwarded == 0
                && (await attempts.ApplyAsync(learner, complete, ct)).XpAwarded
                    == 0
                && !await db.Set<EStudy.Domain.Engagement.Planning.LearningDay>()
                    .AnyAsync()
                && !await db.Set<EStudy.Domain.Engagement.Planning.XpAward>()
                    .AnyAsync(),
            "wrong quiz gives feedback, manual completion and replay create neither a study day nor XP"
        );
        await Denied(
            () =>
                attempts.ApplyAsync(
                    learner,
                    complete with
                    {
                        Kind = "Pause",
                    },
                    ct
                ),
            "learning.conflicting_request"
        );
        await Denied(
            () =>
                lessons.BlockAsync(
                    admin,
                    lesson.Id,
                    live.Id,
                    live.Stamp,
                    "Out of date",
                    ct
                ),
            "platform.stale_revision"
        );
        var retired = await lessons.PreviewAsync(admin, lesson.Id, live.Id, ct);
        await lessons.BlockAsync(
            admin,
            lesson.Id,
            live.Id,
            retired.Version.Stamp,
            "Out of date",
            ct
        );
        await Denied(
            () => attempts.ApplyAsync(learner, complete, ct),
            "content.not_found"
        );
        var teacherState = await accounts.ApplicationAsync(admin, teacher, ct);
        await accounts.DecideAsync(
            admin,
            teacher,
            "Suspended",
            "Review",
            teacherState.Stamp,
            ct
        );
        await Denied(
            () => attempts.ReadAsync(friend, other.AttemptId, ct),
            "content.not_found"
        );
        await Denied(
            () => plans.TodayAsync(teacher, false, ct),
            "platform.forbidden"
        );
        var suspended = await accounts.ApplicationAsync(admin, teacher, ct);
        await accounts.DecideAsync(
            admin,
            teacher,
            "Active",
            null,
            suspended.Stamp,
            ct
        );
        Check(
            (await attempts.ReadAsync(friend, other.AttemptId, ct))
                .Attempt
                .State == "Active",
            "suspension preserves attempts"
        );
        var beforeLeave = await attempts.StartAsync(
            learner,
            new(lesson.Id, Guid.NewGuid()),
            ct
        );
        await classes.LeaveAsync(learner, classroom.Id, joined.Stamp, ct);
        await Denied(
            () => directory.ProgressAsync(learner, classroom.Id, ct),
            "classroom.not_found"
        );
        await Denied(
            () =>
                directory.CommentsAsync(
                    learner,
                    classroom.Id,
                    lesson.Id,
                    false,
                    ct
                ),
            "classroom.not_found"
        );
        await Denied(
            () =>
                comments.WriteAsync(
                    learner,
                    classroom.Id,
                    lesson.Id,
                    "Lost access",
                    null,
                    ct
                ),
            "classroom.not_found"
        );
        await Denied(
            () =>
                attempts.ApplyAsync(
                    learner,
                    new(
                        beforeLeave.AttemptId,
                        "left",
                        "Complete",
                        beforeLeave.Stamp
                    ),
                    ct
                ),
            "content.not_found"
        );
        await Denied(
            () =>
                attempts.ResolveAttemptMediaAsync(
                    learner,
                    first.AttemptId,
                    recording.Id,
                    ct
                ),
            "content.not_found"
        );
        await Denied(
            () =>
                attempts.StartAsync(
                    learner,
                    new(lesson.Id, Guid.NewGuid()),
                    ct
                ),
            "content.not_found"
        );

        return new(
            classroom.Id,
            lesson.Id,
            content,
            second.Id,
            other.AttemptId
        );
    }
}
