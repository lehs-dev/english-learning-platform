using EStudy.Application.Feedback;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseRatingStore(StudyDbContext db)
    : ICourseRatingEligibility,
        ICourseRatingRepository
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

    public Task<LearnerCourseReview?> FindAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<LearnerCourseReview>()
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.CourseId == courseId,
                ct
            );

    public void Add(LearnerCourseReview review) =>
        db.Set<LearnerCourseReview>().Add(review);
}
