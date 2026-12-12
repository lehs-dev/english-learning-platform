using EStudy.Application.Analytics;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherAnalyticsStore(StudyDbContext db)
    : ITeacherAnalyticsStore
{
    public async Task<IReadOnlyList<TeacherAnalyticsVersion>> ReadVersionsAsync(
        Guid teacherId,
        int offset,
        int limit,
        CancellationToken ct
    ) =>
        await Scoped(teacherId)
            .OrderBy(version => version.Title)
            .ThenByDescending(version => version.Number)
            .ThenBy(version => version.Id)
            .Skip(offset)
            .Take(limit)
            .Select(version => new TeacherAnalyticsVersion(
                version.Id,
                version.Title,
                version.Number
            ))
            .ToArrayAsync(ct);

    public Task<Guid?> FindScopedCourseAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    ) =>
        Scoped(teacherId)
            .Where(version => version.Id == versionId)
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(ct);

    public Task<Guid?> FindPublishedCourseAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        Published()
            .Where(version => version.Id == versionId)
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(ct);

    public Task<bool> IsScopedVersionAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    ) => Scoped(teacherId).AnyAsync(version => version.Id == versionId, ct);

    public Task<bool> IsPublishedVersionAsync(
        Guid versionId,
        CancellationToken ct
    ) => Published().AnyAsync(version => version.Id == versionId, ct);

    public Task<TeacherAnalyticsSeal?> ReadSealAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    ) =>
        db.Set<TeacherAnalyticsSeal>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                seal =>
                    seal.CourseVersionId == slice.CourseVersionId
                    && seal.PeriodStartUtc == slice.PeriodStartUtc,
                ct
            );

    public async Task<AnalyticsCounts> ReadCountsAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    )
    {
        // Historical eligibility follows committed enrollment/session facts;
        // withdrawal, suspension and later consent do not reclassify old facts.
        var cohort =
            from session in db.Sessions.AsNoTracking()
            join enrollment in db.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            where
                session.CourseVersionId == slice.CourseVersionId
                && enrollment.CourseVersionId == slice.CourseVersionId
                && session.StartedAt >= slice.PeriodStartUtc
                && session.StartedAt < slice.PeriodEndUtc
            select new { Session = session, LearnerId = enrollment.UserId };
        var completed = cohort.Where(item =>
            item.Session.Status == SessionStatus.Completed
            && item.Session.Completion != null
            && item.Session.CompletedAt != null
            && item.Session.CompletedAt < slice.PeriodEndUtc
        );
        var finalAnswers =
            from item in completed
            join answer in db.AnswerSubmissions.AsNoTracking()
                on item.Session.Id equals answer.SessionId
            where
                answer.MaxPoints > 0
                && answer.OccurredAt <= item.Session.CompletedAt
                && !db.AnswerSubmissions.Any(later =>
                    later.SessionId == answer.SessionId
                    && later.ExerciseId == answer.ExerciseId
                    && later.AttemptNumber > answer.AttemptNumber
                    && later.OccurredAt <= item.Session.CompletedAt
                )
            select new { item.LearnerId, answer.IsCorrect };
        return new(
            await cohort.LongCountAsync(ct),
            await completed.LongCountAsync(ct),
            await cohort
                .Select(item => item.LearnerId)
                .Distinct()
                .LongCountAsync(ct),
            await finalAnswers.LongCountAsync(ct),
            await finalAnswers.LongCountAsync(item => !item.IsCorrect, ct),
            await finalAnswers
                .Select(item => item.LearnerId)
                .Distinct()
                .LongCountAsync(ct)
        );
    }

    public void AddSeal(TeacherAnalyticsSeal seal) =>
        db.Set<TeacherAnalyticsSeal>().Add(seal);

    private IQueryable<CourseVersion> Published() =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version =>
                version.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(publication =>
                        publication.CourseVersionId == version.Id
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
                && !db.CourseVersions.Any(other =>
                    other.CourseId == version.CourseId
                    && other.AuthorId != version.AuthorId
                )
            );

    private IQueryable<CourseVersion> Scoped(Guid teacherId) =>
        Published()
            .Where(version =>
                version.AuthorId == teacherId
                || db.Set<TeacherCourseScope>()
                    .Any(scope =>
                        scope.TeacherId == teacherId
                        && scope.CourseId == version.CourseId
                        && scope.Analytics
                    )
            );
}
