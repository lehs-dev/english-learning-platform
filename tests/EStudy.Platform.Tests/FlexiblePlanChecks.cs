using EStudy.Application.Catalog;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Engagement.Planning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class FlexiblePlanChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        TestClock clock,
        long lessonId,
        long otherLessonId,
        CancellationToken ct
    )
    {
        var learner = users.Friend;
        var db = app.GetRequiredService<PlatformDbContext>();
        var paths = app.GetRequiredService<LearningPathService>();
        var plans = app.GetRequiredService<PlanningService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var xp = app.GetRequiredService<XpService>();
        var path = await paths.DraftAsync(
            users.Admin,
            null,
            new(
                "repeat",
                "Repeat",
                "Level",
                1,
                4,
                [
                    new("First", [new(lessonId)]),
                    new("Second", [new(lessonId)]),
                    new("Third", [new(lessonId)]),
                ]
            ),
            ct
        );
        await paths.PublishAsync(
            users.Admin,
            path.PathKey,
            path.Id,
            path.Stamp,
            ct
        );
        var targets = await plans.TargetsAsync(ct);
        Check(
            targets.Keys.SequenceEqual(new byte[] { 1, 2, 3 })
                && targets.Values.All(t => t.Single() == 4),
            "published level path offers only higher targets"
        );
        var plan = await plans.ChooseAsync(learner, path.Id, null, ct);
        var initial = await plans.ProgressAsync(learner, plan.Id, ct);
        Check(
            initial.Total == 3
                && initial.Upcoming.Count() == 2
                && initial.Today.Count() == 1
                && initial.Completed == 0,
            "a repeated lesson has three separately addressable tasks"
        );
        var last = initial.Tasks.Last();
        await Denied(
            () =>
                attempts.StartAsync(
                    users.Learner,
                    new(
                        lessonId,
                        Guid.NewGuid(),
                        StudyTaskId: last.StudyTaskId
                    ),
                    ct
                ),
            "planning.task_missing"
        );
        await Denied(
            () =>
                attempts.StartAsync(
                    learner,
                    new(
                        otherLessonId,
                        Guid.NewGuid(),
                        StudyTaskId: last.StudyTaskId
                    ),
                    ct
                ),
            "planning.task_missing"
        );
        await Denied(
            () => plans.FinishAsync(learner, plan.Stamp, ct),
            "planning.incomplete"
        );

        async Task<AttemptResponse> Finish(long? taskId)
        {
            var start = await attempts.StartAsync(
                learner,
                new(lessonId, Guid.NewGuid(), StudyTaskId: taskId),
                ct
            );
            var view = await attempts.ReadAsync(learner, start.AttemptId, ct);
            Check(
                view.StudyTaskId == taskId,
                "attempt pins only the requested task"
            );
            var answer = await attempts.ApplyAsync(
                learner,
                new(
                    start.AttemptId,
                    Guid.NewGuid().ToString(),
                    "Answer",
                    start.Stamp,
                    view.Blocks.Single(b => b.Kind == "Quiz").BlockId,
                    1
                ),
                ct
            );
            var command = new AttemptCommand(
                start.AttemptId,
                Guid.NewGuid().ToString(),
                "Complete",
                answer.Stamp
            );
            var result = await attempts.ApplyAsync(learner, command, ct);
            Check(
                (await attempts.ApplyAsync(learner, command, ct)).XpAwarded
                    == result.XpAwarded,
                "completion receipt is stable"
            );
            return result;
        }

        var ahead = await Finish(last.StudyTaskId);
        var progress = await plans.ProgressAsync(learner, plan.Id, ct);
        Check(
            ahead.XpAwarded == 30
                && progress.Completed == 1
                && progress.Early.Single().CompletedAttemptId == ahead.AttemptId
                && progress.Early.Single().CompletedAt
                    == clock.GetUtcNow().UtcDateTime
                && progress.Today.Single().CompletedAttemptId == null
                && (await plans.TodayAsync(learner, false, ct))
                    is { Streak: 0, Day.CheckedInAt: null }
                && (
                    await xp.HistoryAsync(learner, learner, last.StudyDate, ct)
                ).Count == 0,
            "learning ahead awards lesson and perfect on the actual day, without check-in or future XP"
        );
        await Denied(
            () =>
                attempts.StartAsync(
                    learner,
                    new(
                        lessonId,
                        Guid.NewGuid(),
                        StudyTaskId: last.StudyTaskId
                    ),
                    ct
                ),
            "planning.task_missing"
        );
        var today = await Finish(null);
        var free = await Finish(null);
        progress = await plans.ProgressAsync(learner, plan.Id, ct);
        Check(
            today.XpAwarded == 0
                && free.XpAwarded == 0
                && progress.Today.Single().CompletedAttemptId == today.AttemptId
                && progress.Upcoming.Single().StudyTaskId
                    == initial.Tasks[1].StudyTaskId
                && progress.Completed == 2,
            "free study matches today once, never the remaining future task"
        );
        var checkIn = await plans.TodayAsync(learner, true, ct);
        var next = await Finish(initial.Tasks[1].StudyTaskId);
        var early = await plans.ProgressAsync(learner, plan.Id, ct);
        Check(
            checkIn is { Awarded: 15, Streak: 1 }
                && next.XpAwarded == 0
                && early.Percent == 100
                && early.Early.Count() == 2
                && early
                    .Tasks.Select(t => t.CompletedAttemptId)
                    .Distinct()
                    .Count() == 3
                && (await plans.FinishAsync(learner, plan.Stamp, ct)).State
                    == "Finished"
                && (await plans.TodayAsync(learner, true, ct))
                    is { Awarded: 0, Streak: 1 }
                && await db.Set<LearningDay>()
                    .CountAsync(d => d.LearnerId == learner) == 1,
            "three days of work finish early, one day and one streak step"
        );
        clock.Advance(TimeSpan.FromDays(1));
        Check(
            (await plans.TodayAsync(learner, true, ct))
                is { Awarded: 15, Streak: 2 }
                && (await plans.TodayAsync(learner, true, ct))
                    is { Awarded: 0, Streak: 2 },
            "scheduled check-in awards previously completed work once, even on a finished plan"
        );

        clock.Advance(TimeSpan.FromDays(2));
        var latePlan = await plans.ChooseAsync(learner, path.Id, null, ct);
        var lateCheckIn = await plans.TodayAsync(learner, true, ct);
        Check(
            lateCheckIn is { Awarded: 0, Streak: 1 },
            "skipped check-in breaks the streak even if work was done early"
        );
        clock.Advance(TimeSpan.FromDays(2));
        var late = await plans.ProgressAsync(learner, latePlan.Id, ct);
        Check(
            late.Overdue.Count() == 2
                && late.Today.Count() == 1
                && late.Completed == 0,
            "missed days stay pending"
        );
        var onTime = await Finish(null);
        Check(
            (await plans.TodayAsync(learner, true, ct))
                is { Awarded: 15, Streak: 1 }
                && onTime.XpAwarded == 0,
            "today can finish ahead of overdue tasks"
        );
        foreach (var missed in late.Overdue)
        {
            var caughtUp = await Finish(missed.StudyTaskId);
            Check(
                caughtUp.XpAwarded == 0
                    && !(
                        await xp.HistoryAsync(
                            learner,
                            learner,
                            missed.StudyDate,
                            ct
                        )
                    ).Any(e => e.Kind == "Daily"),
                "catch-up cannot pay a past Daily, even for a checked-in day"
            );
        }
        Check(
            (await plans.FinishAsync(learner, latePlan.Stamp, ct)).State
                == "Finished"
                && (await plans.ProgressAsync(learner, latePlan.Id, ct))
                    is { Completed: 3, Percent: 100 }
                && (await plans.TodayAsync(learner, false, ct)).Streak == 1,
            "catch-up finishes a plan without restoring missed streak days"
        );

        var old = await plans.ChooseAsync(learner, path.Id, null, ct);
        var scheduled = (await plans.ProgressAsync(learner, old.Id, ct)).Tasks;
        var saved = await Finish(scheduled[1].StudyTaskId);
        var replacement = await plans.ChooseAsync(
            learner,
            path.Id,
            old.Stamp,
            ct
        );
        var retained = await plans.ProgressAsync(learner, old.Id, ct);
        Check(
            retained.Total == 1
                && retained.Early.Single().CompletedAttemptId == saved.AttemptId
                && (
                    await plans.ProgressAsync(learner, replacement.Id, ct)
                ).Completed == 0
                && await db.Set<StudyTask>()
                    .CountAsync(t =>
                        t.PlanId == old.Id && t.CancelledAt != null
                    ) == 2,
            "replacement preserves finished future tasks and cancels only pending ones"
        );
    }
}
