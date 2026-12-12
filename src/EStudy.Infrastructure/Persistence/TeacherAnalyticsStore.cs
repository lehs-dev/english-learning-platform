using EStudy.Application.Analytics;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherAnalyticsStore(
    StudyDbContext db,
    GovernanceAuthority authority,
    MfaSessionContext session,
    IIdentityAccess identity,
    CoursePublicationStore publications,
    TimeProvider clock
) : ITeacherAnalytics
{
    private IQueryable<CourseVersion> Published() =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(p => p.CourseVersionId == v.Id)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
                && !db.CourseVersions.Any(o =>
                    o.CourseId == v.CourseId && o.AuthorId != v.AuthorId
                )
            );

    private IQueryable<CourseVersion> Scoped(Guid actor) =>
        Published()
            .Where(v =>
                v.AuthorId == actor
                || db.Set<TeacherCourseScope>()
                    .Any(s =>
                        s.TeacherId == actor
                        && s.CourseId == v.CourseId
                        && s.Analytics
                    )
            );

    private async Task<Guid> TeacherAsync(CancellationToken ct)
    {
        var ticket = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw GovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.AccountKind != "Teacher"
            || actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.ReadTeacherAnalytics)
            || !await db.Users.AnyAsync(
                u => u.Id == actor.Id && u.SecurityStamp == ticket.Stamp,
                ct
            )
            || !await TeacherAccessQuery
                .EligibleTeachers(db, Permissions.ReadTeacherAnalytics)
                .ContainsAsync(actor.Id, ct)
        )
            throw GovernanceAuthority.Denied();
        return actor.Id;
    }

    private AnalyticsSlice Slice(Guid version, int year, int month) =>
        AnalyticsSlice.TryCreate(version, year, month, clock.GetUtcNow())
        ?? throw new UseCaseException(
            400,
            "analytics.invalid_month",
            "Choose one of the last 12 closed UTC months."
        );

    private static UseCaseException Missing() =>
        new(
            404,
            "analytics.version_unavailable",
            "Course version unavailable."
        );

    private static TeacherAnalyticsRelease View(
        AnalyticsSlice slice,
        TeacherAnalyticsSeal? row
    ) =>
        new(
            slice.CourseVersionId,
            slice.PeriodStartUtc,
            slice.PeriodEndUtc,
            row?.CompletionRatePercent,
            row?.ErrorRatePercent
        );

    public async Task<TeacherAnalyticsPage> VersionsAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(ct);
        var rows = await Scoped(actor)
            .OrderBy(v => v.Title)
            .ThenByDescending(v => v.Number)
            .ThenBy(v => v.Id)
            .Skip((page - 1) * 50)
            .Take(51)
            .Select(v => new TeacherAnalyticsVersion(v.Id, v.Title, v.Number))
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(rows.Take(50).ToArray(), page, rows.Length > 50);
    }

    public async Task<TeacherAnalyticsRelease> ReadAsync(
        Guid versionId,
        int year,
        int month,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(ct);
        var version = await Scoped(actor)
            .SingleOrDefaultAsync(v => v.Id == versionId, ct)
            ?? throw Missing();
        await publications.AcquireAsync(
            version.CourseId,
            PublicationLock.Shared,
            ct
        );
        if (!await Scoped(actor).AnyAsync(v => v.Id == versionId, ct))
            throw Missing();
        var slice = Slice(versionId, year, month);
        var row = await db.Set<TeacherAnalyticsSeal>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.CourseVersionId == versionId
                    && x.PeriodStartUtc == slice.PeriodStartUtc,
                ct
            );
        await tx.CommitAsync(ct);
        return View(slice, row);
    }

    // Sealing is an explicit privileged command, never a read-side side effect.
    // AllLearners + AllTeachers + exact analytics activation + current MFA step-up.
    // Lock the logical course exclusively against session/publication writes.
    public async Task<TeacherAnalyticsRelease> SealAsync(
        SealAnalyticsInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ReadTeacherAnalytics,
            true,
            true,
            ct
        );
        if (
            !actor.Scopes.Contains(UserManagementScope.AllLearners)
            || !actor.Scopes.Contains(UserManagementScope.AllTeachers)
        )
            throw GovernanceAuthority.Denied();
        if (actor.UserId != input.ExpectedAccountId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );
        var version = await Published()
            .SingleOrDefaultAsync(v => v.Id == input.CourseVersionId, ct)
            ?? throw Missing();
        await publications.AcquireAsync(
            version.CourseId,
            PublicationLock.Exclusive,
            ct
        );
        if (!await Published().AnyAsync(v => v.Id == version.Id, ct))
            throw Missing();
        var slice = Slice(version.Id, input.Year, input.Month);
        var seals = db.Set<TeacherAnalyticsSeal>();
        var existing = await seals
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.CourseVersionId == version.Id
                    && x.PeriodStartUtc == slice.PeriodStartUtc,
                ct
            );
        if (existing is not null)
        {
            await tx.CommitAsync(ct);
            return View(slice, existing);
        }
        // Historical eligibility follows committed enrollment/session facts:
        // withdrawal, suspension, and later consent do not reclassify old facts.
        var cohort =
            from s in db.Sessions.AsNoTracking()
            join e in db.Enrollments.AsNoTracking()
                on s.EnrollmentId equals e.Id
            where
                s.CourseVersionId == version.Id
                && e.CourseVersionId == version.Id
                && s.StartedAt >= slice.PeriodStartUtc
                && s.StartedAt < slice.PeriodEndUtc
            select new { Session = s, LearnerId = e.UserId };
        var completed = cohort.Where(x =>
            x.Session.Status == SessionStatus.Completed
            && x.Session.Completion != null
            && x.Session.CompletedAt != null
            && x.Session.CompletedAt < slice.PeriodEndUtc
        );
        var finals =
            from x in completed
            join a in db.AnswerSubmissions.AsNoTracking()
                on x.Session.Id equals a.SessionId
            where
                a.MaxPoints > 0
                && a.OccurredAt <= x.Session.CompletedAt
                && !db.AnswerSubmissions.Any(later =>
                    later.SessionId == a.SessionId
                    && later.ExerciseId == a.ExerciseId
                    && later.AttemptNumber > a.AttemptNumber
                    && later.OccurredAt <= x.Session.CompletedAt
                )
            select new { x.LearnerId, a.IsCorrect };
        var counts = new AnalyticsCounts(
            await cohort.LongCountAsync(ct),
            await completed.LongCountAsync(ct),
            await cohort.Select(x => x.LearnerId).Distinct().LongCountAsync(ct),
            await finals.LongCountAsync(ct),
            await finals.LongCountAsync(x => !x.IsCorrect, ct),
            await finals.Select(x => x.LearnerId).Distinct().LongCountAsync(ct)
        );
        var rates = AnalyticsContract.Project(slice, counts).Metrics;
        var now = clock.GetUtcNow();
        var seal = new TeacherAnalyticsSeal(
            version.Id,
            slice.PeriodStartUtc,
            now,
            actor.UserId,
            rates?.Completion.RatePercent,
            rates?.Error.RatePercent
        );
        seals.Add(seal);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.UserId,
                    "analytics.teacher.seal",
                    "CourseVersion",
                    version.Id,
                    now,
                    Guid.NewGuid(),
                    new { slice.PeriodStartUtc, input.Reason }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(slice, seal);
    }
}
