using EStudy.Application.Catalog;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Engagement.Planning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class PlanningChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        TestClock clock,
        CancellationToken ct
    )
    {
        var admin = users.Admin;
        var learner = users.Learner;
        var db = app.GetRequiredService<PlatformDbContext>();

        var accounts = app.GetRequiredService<AccountService>();
        var lessons = app.GetRequiredService<LessonService>();
        var paths = app.GetRequiredService<LearningPathService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var plans = app.GetRequiredService<PlanningService>();
        var xp = app.GetRequiredService<XpService>();
        BlockDraft quiz = new(
            "Quiz",
            "Select the plural",
            Choices: [new("cats", true), new("cat", false)],
            Hint: "More than one"
        );
        // Two independent service scopes race the last task against check-in.
        var self = await lessons.CreateAsync(
            admin,
            "Grammar",
            null,
            null,
            null,
            ct
        );
        var catalog = app.GetRequiredService<CatalogService>();
        var optional = await catalog.RegisterAssetAsync(
            admin,
            "Audio",
            "private/examples.wav",
            null,
            null,
            1000,
            ct
        );
        await catalog.ApproveAssetAsync(admin, optional.Id, ct);
        var quizDraft = await lessons.DraftAsync(
            admin,
            self.Id,
            new(
                "Grammar",
                1,
                8,
                "AllRequired",
                [
                    quiz,
                    new BlockDraft(
                        "Audio",
                        AssetId: optional.Id,
                        Required: false
                    ),
                ]
            ),
            ct
        );
        await lessons.PublishAsync(
            admin,
            self.Id,
            quizDraft.Id,
            quizDraft.Stamp,
            ct
        );
        var typing = await lessons.CreateAsync(
            admin,
            "Typing",
            null,
            null,
            null,
            ct
        );
        var textDraft = await lessons.DraftAsync(
            admin,
            typing.Id,
            new(
                "Type",
                1,
                6,
                "AllRequired",
                [
                    new BlockDraft(
                        "Typing",
                        "Hello",
                        "Xin chào",
                        Unit: "Word",
                        AcceptedAnswers: ["Hi"]
                    ),
                ]
            ),
            ct
        );
        await lessons.PublishAsync(
            admin,
            typing.Id,
            textDraft.Id,
            textDraft.Stamp,
            ct
        );
        PathDraft pathInput = new(
            "core",
            "Core",
            "Core",
            1,
            4,
            [new("A1", [new(self.Id), new(typing.Id)])]
        );
        var path = await paths.DraftAsync(admin, null, pathInput, ct);
        await paths.PublishAsync(admin, path.PathKey, path.Id, path.Stamp, ct);
        Check(
            (await plans.PathsAsync(learner, ct)).Single().Id == path.Id,
            "learner can choose a published path"
        );
        var plan = await plans.ChooseAsync(learner, path.Id, null, ct);
        var before = await plans.TodayAsync(learner, false, ct);
        Check(
            before.Tasks.Single().LessonId == self.Id
                && before.Day.CheckedInAt == null,
            "scheduled within daily budget"
        );
        var v2 = await paths.DraftAsync(
            admin,
            path.PathKey,
            pathInput with
            {
                Title = "Core v2",
            },
            ct
        );
        await paths.PublishAsync(admin, path.PathKey, v2.Id, v2.Stamp, ct);
        var replacement = await plans.ChooseAsync(
            learner,
            v2.Id,
            plan.Stamp,
            ct
        );
        Check(
            replacement.StartsOn == before.Day.StudyDate.AddDays(1)
                && (await plans.TodayAsync(learner, false, ct))
                    .Tasks.Single()
                    .PlanId == plan.Id
                && await db.Set<StudyTask>()
                    .AnyAsync(t =>
                        t.PlanId == plan.Id && t.CancelledAt != null
                    ),
            "replacement cancels future tasks, pinned plan retained for today"
        );
        var pinned = await plans.TodayAsync(learner, false, ct);
        Check(
            pinned.Plan?.Id == plan.Id
                && pinned.UpcomingPlan?.Id == replacement.Id,
            "report current and future plans separately"
        );
        var study = await attempts.StartAsync(
            learner,
            new(self.Id, Guid.NewGuid(), Intent: "Test"),
            ct
        );
        var block = (
            await attempts.ReadAsync(learner, study.AttemptId, ct)
        ).Blocks.Single(b => b.Kind == "Quiz");
        await Denied(
            () =>
                attempts.ApplyAsync(
                    learner,
                    new(
                        study.AttemptId,
                        "hint",
                        "Hint",
                        study.Stamp,
                        block.BlockId
                    ),
                    ct
                ),
            "learning.assistance_forbidden"
        );
        var answered = await attempts.ApplyAsync(
            learner,
            new(
                study.AttemptId,
                "quiz",
                "Answer",
                study.Stamp,
                block.BlockId,
                1
            ),
            ct
        );
        Check(
            answered.IsCorrect == null && answered.CanComplete,
            "test hides correctness until completion"
        );
        await using var parallel = app.CreateAsyncScope();
        var otherPlans =
            parallel.ServiceProvider.GetRequiredService<PlanningService>();
        var submission = new AttemptCommand(
            study.AttemptId,
            "finish",
            "Complete",
            answered.Stamp
        );
        Check(
            !study.Stamp.SequenceEqual(answered.Stamp),
            "same-millisecond activity advances attempt stamp"
        );
        await Denied(
            () =>
                attempts.ApplyAsync(
                    learner,
                    submission with
                    {
                        ExpectedStamp = study.Stamp,
                    },
                    ct
                ),
            "learning.session_concurrent_update"
        );

        // A failure in the last insert must undo completion, the daily task and all awards.
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER study.FailReceipt ON study.AttemptActions AFTER INSERT AS
            BEGIN
              IF EXISTS (SELECT 1 FROM inserted WHERE RequestKey='finish')
                THROW 51056, 'Injected failure writing final receipt', 1;
            END
            """
        );
        await Denied(
            () => attempts.ApplyAsync(learner, submission, ct),
            "attempt.invalid_transition"
        );
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER study.FailReceipt");
        Check(
            (await attempts.ReadAsync(learner, study.AttemptId, ct))
                .Attempt
                .State == "Active"
                && (await plans.TodayAsync(learner, false, ct))
                    .Tasks.Single()
                    .CompletedAttemptId == null
                && !await db.Set<XpAward>()
                    .AnyAsync(x => x.AttemptId == study.AttemptId),
            "failed receipt rolls back completion, task and XP"
        );
        // Sequence numbers survive rollback. Simulate the SQL adapter's deadlock-victim
        // signal on the first receipt and require the whole command to run again.
        await db.Database.ExecuteSqlRawAsync(
            "CREATE SEQUENCE study.ReceiptTry AS int START WITH 1 INCREMENT BY 1"
        );
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER study.RetryReceipt ON study.AttemptActions AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE RequestKey='finish')
                BEGIN
                    DECLARE @step int = NEXT VALUE FOR study.ReceiptTry;
                    IF @step=1 THROW 51101, 'Injected retry signal', 1;
                END
            END
            """
        );
        var checking = otherPlans.TodayAsync(learner, true, ct);
        var completing = attempts.ApplyAsync(learner, submission, ct);
        await Task.WhenAll(checking, completing);
        var tries = await db
            .Database.SqlQueryRaw<int>(
                "SELECT CAST(current_value AS int) AS [Value] FROM sys.sequences WHERE name='ReceiptTry'"
            )
            .SingleAsync(ct);
        Check(
            tries == 2,
            "transient receipt failure retries the whole transaction once"
        );
        await db.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER study.RetryReceipt; DROP SEQUENCE study.ReceiptTry"
        );
        var checkedIn = await checking;
        var result = await completing;
        var events = await xp.HistoryAsync(
            learner,
            learner,
            before.Day.StudyDate,
            ct
        );
        Check(
            result.ScorePct == 100
                && result.XpAwarded + checkedIn.Awarded == 45
                && events.Count(e => e.Kind == "Daily") == 1
                && events.Sum(e => e.Points) == 45
                && (await xp.LevelAsync(learner, ct)).TotalXp == 45,
            "concurrent completion and check-in pay exactly 20 + 10 + 15"
        );
        Check(
            (await xp.RankingAsync(learner, 10, ct)).Single().LearnerId
                == learner,
            "leaderboard excludes opt-outs and promoted teachers"
        );
        var daily = events.Single(e => e.Kind == "Daily");
        var request = Guid.NewGuid();
        var reverse = await xp.ReverseAsync(
            admin,
            daily.Id,
            request,
            "Adjustment",
            ct
        );
        Check(
            reverse.Points == -15
                && reverse.Id
                    == (
                        await xp.ReverseAsync(
                            admin,
                            daily.Id,
                            request,
                            "Adjustment",
                            ct
                        )
                    ).Id,
            "reversal idempotency"
        );
        await Denied(
            () => xp.ReverseAsync(admin, daily.Id, request, "Different", ct),
            "xp.conflicting_request"
        );
        await Denied(
            () => xp.ReverseAsync(admin, daily.Id, Guid.NewGuid(), "Again", ct),
            "xp.already_reversed"
        );
        clock.Advance(TimeSpan.FromMinutes(1));
        var again = await plans.TodayAsync(learner, true, ct);
        Check(
            again.Awarded == 0
                && again.Day.CheckedInAt == checkedIn.Day.CheckedInAt
                && (await xp.LevelAsync(learner, ct)).TotalXp == 30,
            "reversal cannot reopen first check-in or daily reward"
        );
        var preferences = (await accounts.PreferencesAsync(learner, ct))!;
        await accounts.SetPreferencesAsync(
            learner,
            new(1, 3, 10, "UTC", InRanking: true),
            preferences.Stamp,
            ct
        );
        Check(
            (await plans.TodayAsync(learner, false, ct)).Day.TimeZoneId
                == before.Day.TimeZoneId,
            "timezone change deferred"
        );
        clock.Advance(TimeSpan.FromHours(10));
        var tomorrow = await plans.TodayAsync(learner, false, ct);
        Check(
            tomorrow.Day.TimeZoneId == "UTC"
                && tomorrow.Day.StartUtc == before.Day.EndUtc
                && tomorrow.Day.StudyDate == replacement.StartsOn
                && tomorrow.Tasks.Single().PlanId == replacement.Id,
            "next day starts at pinned boundary after zone change"
        );
        var retake = await attempts.StartAsync(
            learner,
            new(self.Id, Guid.NewGuid()),
            ct
        );
        var miss = await attempts.ApplyAsync(
            learner,
            new(
                retake.AttemptId,
                "miss",
                "Answer",
                retake.Stamp,
                block.BlockId,
                2
            ),
            ct
        );
        var closedMiss = await attempts.ApplyAsync(
            learner,
            new(retake.AttemptId, "again", "Complete", miss.Stamp),
            ct
        );
        var retry = await attempts.StartAsync(
            learner,
            new(self.Id, Guid.NewGuid(), RetryOfId: retake.AttemptId),
            ct
        );
        Check(
            await attempts.ResolveAttemptMediaAsync(
                learner,
                retake.AttemptId,
                optional.Id,
                ct
            ) == optional.Location,
            "source attempt has optional recording"
        );
        await Denied(
            () =>
                attempts.ResolveAttemptMediaAsync(
                    learner,
                    retry.AttemptId,
                    optional.Id,
                    ct
                ),
            "content.not_found"
        );
        var corrected = await attempts.ApplyAsync(
            learner,
            new(
                retry.AttemptId,
                "correct",
                "Answer",
                retry.Stamp,
                block.BlockId,
                1
            ),
            ct
        );
        var retried = await attempts.ApplyAsync(
            learner,
            new(retry.AttemptId, "retried", "Complete", corrected.Stamp),
            ct
        );
        Check(
            closedMiss.XpAwarded == 0
                && retried.XpAwarded == 0
                && retried.ScorePct == 100
                && (await plans.TodayAsync(learner, true, ct)).Awarded == 15,
            "no repeat lesson XP across paths, retry awards nothing, check-in after task pays daily"
        );
        var history = (await attempts.ProgressAsync(learner, ct)).Single(p =>
            p.LessonId == self.Id
        );
        Check(
            history.BestScore == 100
                && history.FirstCompletedAt?.Kind == DateTimeKind.Utc,
            "progress reads original attempts in UTC"
        );
        var typeStart = await attempts.StartAsync(
            learner,
            new(typing.Id, Guid.NewGuid()),
            ct
        );
        var typeView = (
            await attempts.ReadAsync(learner, typeStart.AttemptId, ct)
        ).Blocks.Single();
        var saved = await attempts.ApplyAsync(
            learner,
            new(
                typeStart.AttemptId,
                "draft",
                "Draft",
                typeStart.Stamp,
                typeView.BlockId,
                AnswerText: "H"
            ),
            ct
        );
        var paused = await attempts.ApplyAsync(
            learner,
            new(saved.AttemptId, "pause", "Pause", saved.Stamp),
            ct
        );
        Check(
            typeView.TextEn == null
                && (await attempts.ReadAsync(learner, paused.AttemptId, ct))
                    .Blocks.Single()
                    .DraftText == "H",
            "hidden key and paused draft"
        );
        var resumed = await attempts.ApplyAsync(
            learner,
            new(paused.AttemptId, "resume", "Resume", paused.Stamp),
            ct
        );
        var shown = await attempts.ApplyAsync(
            learner,
            new(
                paused.AttemptId,
                "show",
                "Reveal",
                resumed.Stamp,
                typeView.BlockId
            ),
            ct
        );
        var typed = await attempts.ApplyAsync(
            learner,
            new(
                paused.AttemptId,
                "typed",
                "Answer",
                shown.Stamp,
                typeView.BlockId,
                AnswerText: "hi"
            ),
            ct
        );
        var typedDone = await attempts.ApplyAsync(
            learner,
            new(paused.AttemptId, "typed-end", "Complete", typed.Stamp),
            ct
        );
        Check(
            typed.IsCorrect == true && typedDone.XpAwarded == 20,
            "alternative typed answer, reveal excludes perfect award"
        );
        await FlexiblePlanChecks.RunAsync(
            app,
            users,
            clock,
            self.Id,
            typing.Id,
            ct
        );
    }
}
