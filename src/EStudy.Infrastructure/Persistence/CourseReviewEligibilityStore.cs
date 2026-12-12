using EStudy.Application.Governance;
using EStudy.Domain.Content;
using EStudy.Domain.Governance;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseReviewEligibilityStore(StudyDbContext db)
    : ICourseReviewEligibility,
        ICourseReviewRepository
{
    internal IQueryable<CourseVersion> Visible =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(w =>
                        w.CourseVersionId == v.Id
                        && w.CourseId == v.CourseId
                        && w.EndedAt == null
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
            );

    public Task<Guid?> ResolveVisibleCourseAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        Visible
            .Where(v => v.Id == versionId)
            .Select(v => (Guid?)v.CourseId)
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasActiveOrCompletedEnrollmentAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        (
            from e in db.Enrollments.AsNoTracking()
            join v in db.CourseVersions.AsNoTracking()
                on e.CourseVersionId equals v.Id
            where
                e.UserId == userId
                && v.CourseId == courseId
                && (
                    e.Status == EnrollmentStatus.Active
                    || e.Status == EnrollmentStatus.Completed
                )
            select e.Id
        ).AnyAsync(ct);

    public Task<CourseReview?> FindAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<CourseReview>()
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.CourseId == courseId,
                ct
            );

    public void Add(CourseReview review) => db.Set<CourseReview>().Add(review);
}
