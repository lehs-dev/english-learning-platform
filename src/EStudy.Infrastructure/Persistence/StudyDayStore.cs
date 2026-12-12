using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EStudy.Infrastructure.Persistence;

internal sealed class StudyDayStore(StudyDbContext db, IUnitOfWork unitOfWork)
    : IStudyDayQueries,
        IStudyActivityCommit,
        IStudyPreferenceCommit,
        IStudyDayCheckIn
{
    private DbSet<StudyDay> Days => db.Set<StudyDay>();

    public async Task<IDbContextTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await AcquireAsync(learnerId, ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    // For a transaction that already owns the governance lock. Never acquire
    // governance after this lock or a course-publication lock.
    internal async Task AcquireAsync(Guid learnerId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Learner lock requires an existing transaction."
            );
        // All engagement writers and timezone/goal edits synchronize per Learner.
        // The lock also protects first XP eligibility across logical lesson versions.
        var resource = $"EStudy:StudyDay:{learnerId:D}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51071, 'Could not lock learner study activity.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51071)
        {
            throw new UseCaseException(
                409,
                "engagement.source_busy",
                "Study activity is busy. Refresh and retry."
            );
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
        await unitOfWork.CommitAsync(ct);
        await transaction.CommitAsync(ct);
    }

    internal async Task<IDbContextTransaction> BeginCourseActivityAsync(
        Guid learnerId,
        Session session,
        DateTimeOffset observedAt,
        CancellationToken ct
    )
    {
        // Serialize the commit decision with account suspension and course takedown.
        var transaction = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct,
            shared: true
        );
        try
        {
            var eligible = await db.Users.AnyAsync(
                user =>
                    user.Id == learnerId
                    && user.EmailConfirmed
                    && (
                        !user.LockoutEnabled
                        || user.LockoutEnd == null
                        || user.LockoutEnd <= observedAt
                    )
                    && !db.AccountStates.Any(state =>
                        state.UserId == learnerId
                        && (
                            state.IsSuspended
                            || state.ActivationState != "Active"
                            || state.AccountKind != "Learner"
                        )
                    ),
                ct
            );
            if (!eligible)
                throw new UseCaseException(
                    401,
                    "identity.account_unavailable",
                    "Tài khoản hiện không thể tiếp tục học."
                );
            await AcquireAsync(learnerId, ct);
            if (
                !await db.Enrollments.AnyAsync(
                    row =>
                        row.Id == session.EnrollmentId
                        && row.UserId == learnerId
                        && row.CourseVersionId == session.CourseVersionId
                        && row.Status != EnrollmentStatus.Withdrawn,
                    ct
                )
                || await db.Set<CourseVersionAccessBlock>()
                    .AnyAsync(
                        row => row.CourseVersionId == session.CourseVersionId,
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

    async Task IStudyPreferenceCommit.CommitAsync(
        Guid learnerId,
        DateTimeOffset changedAt,
        CancellationToken ct
    )
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await BeginAsync(learnerId, ct)
            : null;
        if (transaction is null)
            await AcquireAsync(learnerId, ct);
        // AsNoTracking reads the original persisted settings before their tracked edits are saved.
        await StageDayAsync(learnerId, changedAt, ct);
        await unitOfWork.CommitAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
    }

    internal void StageSessionObservation(
        Session session,
        ObservedStudyInterval interval,
        DateTimeOffset observedAt
    ) =>
        db.Set<SessionStudyObservation>()
            .Add(new(session, interval, observedAt));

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
                db.Set<XpLedgerEntry>()
                    .Add(
                        new(
                            learnerId,
                            XpGrant.DailyGoal(day.Id),
                            day.Id,
                            observedAt
                        )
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
        var local = Days.Local.SingleOrDefault(day =>
            day.LearnerId == learnerId && day.StartUtc <= at && at < day.EndUtc
        );
        if (local is not null)
            return local;
        var existing = await Days.Include(day => day.Intervals)
            .SingleOrDefaultAsync(
                day =>
                    day.LearnerId == learnerId
                    && day.StartUtc <= at
                    && at < day.EndUtc,
                ct
            );
        if (existing is not null)
            return existing;
        var previous = await Days.Where(day =>
                day.LearnerId == learnerId && day.EndUtc <= at
            )
            .OrderByDescending(day => day.EndUtc)
            .FirstOrDefaultAsync(ct);
        var staged = Days
            .Local.Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
            .MaxBy(day => day.EndUtc);
        if (
            staged is not null
            && (previous is null || staged.EndUtc > previous.EndUtc)
        )
            previous = staged;
        var window = await PinAsync(learnerId, at, previous, ct);
        var day = new StudyDay(Guid.NewGuid(), learnerId, window);
        Days.Add(day);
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
        await unitOfWork.CommitAsync(ct);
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
        var owned = Days.AsNoTracking()
            .Where(day => day.LearnerId == learnerId);
        var current = await owned.SingleOrDefaultAsync(
            day => day.StartUtc <= at && at < day.EndUtc,
            ct
        );
        var previous = current is null
            ? await owned
                .Where(day => day.EndUtc <= at)
                .OrderByDescending(day => day.EndUtc)
                .FirstOrDefaultAsync(ct)
            : null;
        var window = current?.Window
            ?? await PinAsync(learnerId, at, previous, ct);
        var qualified = current?.QualifiedAt is not null;
        var endDate = qualified ? window.Date : window.Date.AddDays(-1);
        var dates = await owned
            .Where(day => day.Date <= endDate && day.QualifiedAt != null)
            .Select(day => day.Date)
            .ToListAsync(ct);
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
        var profile = await db
            .LearningProfiles.AsNoTracking()
            .Where(p => p.UserId == learnerId)
            .Select(p => new { p.TimeZoneId, p.DailyMinutes })
            .SingleAsync(ct);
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
