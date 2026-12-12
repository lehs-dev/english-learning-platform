using EStudy.Application.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Engagement;

internal static class StudyDayCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study day characterization",
            (
                "Study activity checks account then learner lock then enrollment and takedown",
                CourseAccess
            ),
            (
                "Legacy accounts without state and lockout ending now remain eligible",
                EligibilityBoundary
            ),
            ("Failed learner lock disposes its owned transaction", LockFailure),
            (
                "Staging reuses pinned settings and chooses the latest staged previous day",
                PinnedWindows
            ),
            (
                "Midnight intervals split into two days and overlap grants the goal once",
                ObservationUnion
            ),
            (
                "Check-in records only check-in and rejects a changed date atomically",
                ExplicitCheckIn
            ),
            (
                "Preference edits stage persisted settings and preserve an outer transaction",
                PreferenceCommit
            ),
            (
                "Qualified-day streak projection uses the correct end date",
                StreakProjection
            ),
            (
                "Session observation and day updates share one commit",
                ActivityCommit
            )
        );

    private static async Task CourseAccess()
    {
        var environment = new InMemoryStudyDays();
        var session = environment.CreateSession();
        environment.Account = environment.Account! with { IsSuspended = true };
        await UseCaseErrorAsync(401, "identity.account_unavailable", () =>
            environment.Service.BeginCourseActivityAsync(
                environment.LearnerId,
                session,
                InMemoryStudyDays.Now,
                default
            )
        );
        Equal(
            "security:shared,account,rollback",
            string.Join(',', environment.Events)
        );
        Equal(true, environment.Transactions.Single().Disposed);
        environment.Account = environment.Account with { IsSuspended = false };
        environment.Enrollment = Enrollment.Create(
            session.EnrollmentId,
            Guid.NewGuid(),
            session.CourseVersionId,
            Guid.NewGuid(),
            InMemoryStudyDays.Now
        );
        environment.Events.Clear();
        await UseCaseErrorAsync(404, "content.not_found", () =>
            environment.Service.BeginCourseActivityAsync(
                environment.LearnerId,
                session,
                InMemoryStudyDays.Now,
                default
            )
        );
        Equal(
            "security:shared,account,study-day-lock,enrollment,rollback",
            string.Join(',', environment.Events)
        );
        environment.Enrollment = Enrollment.Create(
            session.EnrollmentId,
            environment.LearnerId,
            session.CourseVersionId,
            Guid.NewGuid(),
            InMemoryStudyDays.Now
        );
        environment.Blocked = true;
        environment.Events.Clear();
        await UseCaseErrorAsync(404, "content.not_found", () =>
            environment.Service.BeginCourseActivityAsync(
                environment.LearnerId,
                session,
                InMemoryStudyDays.Now,
                default
            )
        );
        Equal(
            "security:shared,account,study-day-lock,enrollment,blocked,rollback",
            string.Join(',', environment.Events)
        );
    }

    private static async Task EligibilityBoundary()
    {
        var environment = new InMemoryStudyDays();
        var session = environment.CreateSession();
        environment.Account = new(
            true,
            true,
            InMemoryStudyDays.Now,
            false,
            false,
            null,
            null
        );
        await using var transaction =
            await environment.Service.BeginCourseActivityAsync(
                environment.LearnerId,
                session,
                InMemoryStudyDays.Now,
                default
            );
        await transaction.CommitAsync(default);
        Equal(true, environment.Transactions.Single().Committed);
    }

    private static async Task LockFailure()
    {
        var environment = new InMemoryStudyDays
        {
            AcquireError = new IOException("busy"),
        };
        await ThrowsAsync<IOException>(() =>
            environment.Service.BeginAsync(environment.LearnerId, default)
        );
        Equal(
            "transaction,study-day-lock,rollback",
            string.Join(',', environment.Events)
        );
        Equal(true, environment.Transactions.Single().Disposed);
    }

    private static async Task PinnedWindows()
    {
        var environment = new InMemoryStudyDays();
        var service = environment.Service;
        var day = await service.StageDayAsync(
            environment.LearnerId,
            InMemoryStudyDays.Now,
            default
        );
        environment.Preferences = new("Asia/Ho_Chi_Minh", 40);
        var replay = await service.StageDayAsync(
            environment.LearnerId,
            InMemoryStudyDays.Now.AddMinutes(1),
            default
        );
        Equal(true, ReferenceEquals(day, replay));
        Equal("UTC", replay.TimeZoneId);
        Equal(5, replay.GoalMinutes);
        var next = await service.StageDayAsync(
            environment.LearnerId,
            day.EndUtc.AddMinutes(1),
            default
        );
        Equal(day.Date.AddDays(1), next.Date);
        Equal(day.EndUtc, next.StartUtc);
        Equal("Asia/Ho_Chi_Minh", next.TimeZoneId);
        Equal(40, next.GoalMinutes);
        Equal(2, environment.Staged.Count);
    }

    private static async Task ObservationUnion()
    {
        var environment = new InMemoryStudyDays();
        var midnight = new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero);
        await environment.Service.StageIntervalAsync(
            environment.LearnerId,
            ObservedStudyInterval.Between(
                midnight.AddMinutes(-1),
                midnight.AddMinutes(1)
            ),
            midnight.AddMinutes(1),
            default
        );
        Equal(2, environment.Staged.Count);
        Equal(
            true,
            environment.Staged.All(day =>
                day.ActiveTicks == TimeSpan.FromMinutes(1).Ticks
            )
        );
        Equal(0, environment.Grants.Count);
        var goal = new InMemoryStudyDays();
        for (var i = 0; i < 3; i++)
        {
            var start = InMemoryStudyDays.Now.AddMinutes(i * 2);
            await goal.Service.StageIntervalAsync(
                goal.LearnerId,
                ObservedStudyInterval.Between(start, start.AddMinutes(2)),
                start.AddMinutes(2),
                default
            );
        }
        await goal.Service.StageIntervalAsync(
            goal.LearnerId,
            ObservedStudyInterval.Between(
                InMemoryStudyDays.Now.AddMinutes(4),
                InMemoryStudyDays.Now.AddMinutes(6)
            ),
            InMemoryStudyDays.Now.AddMinutes(7),
            default
        );
        Equal(1, goal.Grants.Count);
        Equal(XpGrantKind.DailyGoal, goal.Grants.Single().Grant.Kind);
        Equal(15, goal.Grants.Single().Grant.Delta);
        Equal(TimeSpan.FromMinutes(6).Ticks, goal.Staged.Single().ActiveTicks);
        Equal<DateTimeOffset?>(null, goal.Staged.Single().QualifiedAt);
    }

    private static async Task ExplicitCheckIn()
    {
        var environment = new InMemoryStudyDays();
        await UseCaseErrorAsync(409, "engagement.study_day_changed", () =>
            environment.Service.CheckInAsync(
                environment.LearnerId,
                new(2026, 12, 11),
                InMemoryStudyDays.Now,
                default
            )
        );
        Equal(0, environment.Staged.Count);
        Equal(false, environment.Transactions.Single().Committed);
        var view = await environment.Service.CheckInAsync(
            environment.LearnerId,
            new(2026, 12, 12),
            InMemoryStudyDays.Now,
            default
        );
        Equal<DateTimeOffset?>(InMemoryStudyDays.Now, view.CheckedInAt);
        Equal(false, view.Qualified);
        Equal(0L, view.ActiveSeconds);
        Equal(0, environment.Grants.Count);
        Equal(true, environment.Transactions[^1].Committed);
    }

    private static async Task PreferenceCommit()
    {
        var environment = new InMemoryStudyDays { ExternalTransaction = true };
        await ((IStudyPreferenceCommit)environment.Service).CommitAsync(
            environment.LearnerId,
            InMemoryStudyDays.Now,
            default
        );
        Equal(0, environment.Transactions.Count);
        Equal(true, environment.HasTransaction);
        Equal(5, environment.Persisted.Single().GoalMinutes);
        Equal(
            true,
            environment.Events.IndexOf("preferences:persisted")
                < environment.Events.IndexOf("save")
        );
        var failure = new InMemoryStudyDays
        {
            SaveError = new IOException("save failed"),
        };
        await ThrowsAsync<IOException>(() =>
            ((IStudyPreferenceCommit)failure.Service).CommitAsync(
                failure.LearnerId,
                InMemoryStudyDays.Now,
                default
            )
        );
        Equal(0, failure.Staged.Count);
        Equal(false, failure.Transactions.Single().Committed);
        Equal(true, failure.Transactions.Single().Disposed);
    }

    private static async Task StreakProjection()
    {
        var environment = new InMemoryStudyDays();
        foreach (var offset in new[] { -2, -1 })
        {
            var at = InMemoryStudyDays.Now.AddDays(offset);
            var day = new StudyDay(
                Guid.NewGuid(),
                environment.LearnerId,
                StudyDayWindow.Pin(at, TimeZoneInfo.Utc, 5)
            );
            day.QualifyFromCompletion(Guid.NewGuid(), at);
            environment.Persisted.Add(day);
        }
        var view = await environment.Service.CurrentAsync(
            environment.LearnerId,
            InMemoryStudyDays.Now,
            default
        );
        Equal(2, view.StreakDays);
        Equal(false, view.Qualified);
        var today = new StudyDay(
            Guid.NewGuid(),
            environment.LearnerId,
            StudyDayWindow.Pin(InMemoryStudyDays.Now, TimeZoneInfo.Utc, 5)
        );
        today.QualifyFromDueReview(Guid.NewGuid(), InMemoryStudyDays.Now);
        environment.Persisted.Add(today);
        view = await environment.Service.CurrentAsync(
            environment.LearnerId,
            InMemoryStudyDays.Now,
            default
        );
        Equal(3, view.StreakDays);
        Equal(true, view.Qualified);
    }

    private static async Task ActivityCommit()
    {
        var environment = new InMemoryStudyDays();
        var session = environment.CreateSession();
        var now = InMemoryStudyDays.Now.AddMinutes(1);
        session.RecordAcceptedActivity(now, Guid.NewGuid());
        var interval = ObservedStudyInterval.Between(
            InMemoryStudyDays.Now,
            now
        );
        await environment.Service.CommitAsync(
            environment.LearnerId,
            session,
            interval,
            now,
            default
        );
        Equal(1, environment.Observations.Count);
        Equal(1, environment.Saves);
        Equal(true, environment.Transactions.Single().Committed);
        var failed = new InMemoryStudyDays
        {
            SaveError = new IOException("save failed"),
        };
        var other = failed.CreateSession();
        other.RecordAcceptedActivity(now, Guid.NewGuid());
        await ThrowsAsync<IOException>(() =>
            failed.Service.CommitAsync(
                failed.LearnerId,
                other,
                interval,
                now,
                default
            )
        );
        Equal(0, failed.Observations.Count);
        Equal(0, failed.Staged.Count);
        Equal(false, failed.Transactions.Single().Committed);
    }
}
