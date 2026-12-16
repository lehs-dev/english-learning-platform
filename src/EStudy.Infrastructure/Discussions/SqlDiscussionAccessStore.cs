using EStudy.Application.Discussions;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Discussions;

internal sealed class SqlDiscussionAccessStore(StudyDbContext db)
    : IDiscussionAccessStore
{
    public Task<Guid?> FindAuthoredCourseAsync(
        Guid teacherId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    ) =>
        AvailableVersion(versionId, lessonId)
            .Where(version => version.AuthorId == teacherId)
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Guid?> FindEnrolledCourseAsync(
        Guid learnerId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    ) =>
        AvailableVersion(versionId, lessonId)
            .Where(version =>
                db.Enrollments.Any(enrollment =>
                    enrollment.CourseVersionId == version.Id
                    && enrollment.UserId == learnerId
                    && enrollment.Status != EnrollmentStatus.Withdrawn
                )
            )
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(cancellationToken);

    private IQueryable<CourseVersion> AvailableVersion(
        Guid versionId,
        Guid lessonId
    ) =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version =>
                version.Id == versionId
                && version.Status == PublicationStatus.Published
                && version.Lessons.Any(lesson => lesson.Id == lessonId)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == versionId)
            );
}
