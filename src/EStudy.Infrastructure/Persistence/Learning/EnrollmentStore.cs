using EStudy.Application.Content;
using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EnrollmentStore(
    StudyDbContext db,
    CourseCatalogStore courses
) : IEnrollmentRepository, IEnrollmentQueries
{
    public Task<Enrollment?> FindAsync(
        Guid userId,
        Guid courseVersionId,
        CancellationToken ct
    ) =>
        db
            .Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(
                e => e.UserId == userId && e.CourseVersionId == courseVersionId,
                ct
            );

    public Task<Enrollment?> FindByIdAsync(
        Guid enrollmentId,
        CancellationToken ct
    ) =>
        db
            .Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == enrollmentId, ct);

    public void Add(Enrollment enrollment) => db.Enrollments.Add(enrollment);

    public async Task<IReadOnlyList<EnrollmentDto>> ListAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        await Project(
                db.Enrollments.AsNoTracking()
                    .Where(e => e.UserId == userId)
                    .OrderByDescending(e => e.EnrolledAt)
                    .ThenBy(e => e.Id),
                includeProgress: true
            )
            .Take(50)
            .ToListAsync(ct);

    public Task<EnrollmentDto?> GetForVersionAsync(
        Guid userId,
        Guid courseVersionId,
        CancellationToken ct
    ) =>
        Project(
                db.Enrollments.AsNoTracking()
                    .Where(e =>
                        e.UserId == userId
                        && e.CourseVersionId == courseVersionId
                    )
            )
            .SingleOrDefaultAsync(ct);

    public Task<EnrollmentDto?> GetForCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        Project(
                db.Enrollments.AsNoTracking()
                    .Where(e =>
                        e.UserId == userId
                        && e.Status != EnrollmentStatus.Withdrawn
                    )
                    .Where(e =>
                        db.CourseVersions.Any(version =>
                            version.CourseId == courseId
                            && version.Id == e.CourseVersionId
                        )
                    )
                    .OrderBy(e => e.EnrolledAt)
                    .ThenBy(e => e.Id)
            )
            .FirstOrDefaultAsync(ct);

    public Task<CoursePreview?> GetOutlineAsync(
        Guid courseVersionId,
        CancellationToken ct
    ) => courses.PinnedOutlineAsync(courseVersionId, ct);

    private IQueryable<EnrollmentDto> Project(
        IQueryable<Enrollment> enrollments,
        bool includeProgress = false
    )
    {
        var completed = ProgressStore.CompletedSessions(db);
        return from enrollment in enrollments
            join version in db.CourseVersions.AsNoTracking()
                on enrollment.CourseVersionId equals version.Id
            select new EnrollmentDto(
                enrollment.Id,
                enrollment.CourseVersionId,
                version.CourseId,
                version.Title,
                version.Level.ToString(),
                enrollment.Status.ToString(),
                enrollment.EnrolledAt,
                includeProgress
                    ? version.Lessons.Any()
                        && version.Lessons.All(lesson =>
                            completed.Any(session =>
                                session.EnrollmentId == enrollment.Id
                                && session.CourseVersionId == version.Id
                                && session.LessonId == lesson.Id
                            )
                        )
                    : null
            );
    }
}
