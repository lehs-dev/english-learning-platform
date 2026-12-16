using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Engagement;

public sealed class StudyDayService(
    IStudyDayPersistence store,
    IStudyDayTransactions transactions
)
    : IStudyDayQueries,
        IStudyActivityCommit,
        IStudyPreferenceCommit,
        IStudyDayCheckIn,
        IStudyDayStaging
{
    public async Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var transaction = await transactions.BeginAsync(ct);
        try
        {
            await transactions.AcquireAsync(learnerId, ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public async Task<IApplicationTransaction> BeginCourseActivityAsync(
        Guid learnerId,
        Session session,
        DateTimeOffset observedAt,
        CancellationToken ct
    )
    {
        // Account eligibility is serialized with governance before taking the learner lock.
        var transaction = await transactions.BeginSharedGovernanceAsync(ct);
        try
        {
            var account = await store.ReadAccountAsync(learnerId, ct);
            if (
                account is null
                || !account.EmailConfirmed
                || account.LockoutEnabled && account.LockoutEnd > observedAt
                || account.HasState
                    && (
                        account.IsSuspended
                        || account.ActivationState != "Active"
                        || account.AccountKind != "Learner"
                    )
            )
                throw new UseCaseException(
                    401,
                    "identity.account_unavailable",
                    "Tài khoản hiện không thể tiếp tục học."
                );
            await transactions.AcquireAsync(learnerId, ct);
            var enrollment = await store.ReadEnrollmentAsync(
                session.EnrollmentId,
                ct
            );
            if (
                enrollment is null
                || enrollment.UserId != learnerId
                || enrollment.CourseVersionId != session.CourseVersionId
                || enrollment.Status == EnrollmentStatus.Withdrawn
                || await store.IsVersionBlockedAsync(
                    session.CourseVersionId,
                    ct
                )
            )
                throw CourseVersionAccess.Denied();
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public async Task CommitAsync(
        Guid learnerId,
        Session session,
        ObservedStudyInterval? interval,
        DateTimeOffset observedAt,
        CancellationToken ct
    )
    {
        await using var transaction = await BeginCourseActivityAsync(
            learnerId,
            session,
            observedAt,
            ct
        );
        if (interval is not null)
        {
            StageSessionObservation(session, interval, observedAt);
            await StageIntervalAsync(learnerId, interval, observedAt, ct);
        }
        await store.SaveAsync(ct);
        await transaction.CommitAsync(ct);
    }

    async Task IStudyPreferenceCommit.CommitAsync(
        Guid learnerId,
        DateTimeOffset changedAt,
        CancellationToken ct
    )
    {
        await using var transaction = transactions.HasTransaction
            ? null
            : await BeginAsync(learnerId, ct);
        if (transaction is null)
            await transactions.AcquireAsync(learnerId, ct);
        // Read persisted preferences before the tracked profile edits are saved.
        await StageDayAsync(learnerId, changedAt, ct);
        await store.SaveAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
    }

    public void StageSessionObservation(
        Session session,
        ObservedStudyInterval interval,
        DateTimeOffset observedAt
    ) => store.AddObservation(new(session, interval, observedAt));

    public async Task StageIntervalAsync(
        Guid learnerId,
        ObservedStudyInterval interval,
        DateTimeOffset observedAt,
        CancellationToken ct
    )
    {
        for (var at = interval.StartUtc; at < interval.EndUtc; )
        {
            var day = await StageDayAsync(learnerId, at, ct);
            if (day.Observe(Guid.NewGuid(), interval, observedAt))
                store.AddGrant(
                    learnerId,
                    XpGrant.DailyGoal(day.Id),
                    day.Id,
                    observedAt
                );
            at = day.EndUtc;
        }
    }

    public async Task<StudyDay> StageDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        if (store.FindStagedDay(learnerId, at) is { } local)
            return local;
        if (await store.FindDayAsync(learnerId, at, ct) is { } existing)
            return existing;
        var previous = await store.FindPreviousAsync(learnerId, at, ct);
        var staged = store.FindStagedPrevious(learnerId, at);
        if (
            staged is not null
            && (previous is null || staged.EndUtc > previous.EndUtc)
        )
            previous = staged;
        var window = await PinAsync(learnerId, at, previous, ct);
        var day = new StudyDay(Guid.NewGuid(), learnerId, window);
        store.Add(day);
        return day;
    }

    public async Task<StudyDaySummary> CheckInAsync(
        Guid learnerId,
        DateOnly expectedDate,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        await using var transaction = await BeginAsync(learnerId, ct);
        var day = await StageDayAsync(learnerId, at, ct);
        if (day.Date != expectedDate)
            throw new UseCaseException(
                409,
                "engagement.study_day_changed",
                "Study day changed. Refresh and retry."
            );
        day.CheckIn(at);
        await store.SaveAsync(ct);
        var result = await CurrentAsync(learnerId, at, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<StudyDaySummary> CurrentAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        var current = await store.ReadDayAsync(learnerId, at, ct);
        var previous = current is null
            ? await store.ReadPreviousAsync(learnerId, at, ct)
            : null;
        var window = current?.Window
            ?? await PinAsync(learnerId, at, previous, ct);
        var qualified = current?.QualifiedAt is not null;
        var endDate = qualified ? window.Date : window.Date.AddDays(-1);
        var dates = await store.ReadQualifiedDatesAsync(learnerId, endDate, ct);
        return new(
            window.Date,
            window.TimeZoneId,
            window.GoalMinutes,
            (current?.ActiveTicks ?? 0) / TimeSpan.TicksPerSecond,
            current?.GoalReachedAt is not null,
            qualified,
            Streak.CountEndingOn(dates, endDate),
            current?.CheckedInAt
        );
    }

    private async Task<StudyDayWindow> PinAsync(
        Guid learnerId,
        DateTimeOffset at,
        StudyDay? previous,
        CancellationToken ct
    )
    {
        var profile = await store.ReadPreferencesAsync(learnerId, ct);
        var window = StudyDayWindow.Pin(
            at,
            TimeZoneInfo.FindSystemTimeZoneById(profile.TimeZoneId),
            profile.DailyMinutes,
            previous?.Window
        );
        if (!window.Contains(at))
            throw new InvalidOperationException(
                "Pinned study day must contain the observation."
            );
        return window;
    }
}
