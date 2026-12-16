using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherCourseScopeStore(StudyDbContext db)
    : ITeacherCourseScopeStore
{
    public Task<TeacherCourseScopeTarget?> FindTargetAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version => version.Id == versionId)
            .Select(version => new TeacherCourseScopeTarget(
                version.Id,
                version.CourseId,
                version.AuthorId
            ))
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasConflictingProvenanceAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    ) =>
        db.CourseVersions.AnyAsync(
            version =>
                version.CourseId == courseId
                && (
                    version.AuthorId != authorId
                    || !version.ContributorProvenanceComplete
                ),
            ct
        );

    public Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<TeacherCourseScope>()
            .AsNoTracking()
            .Where(scope =>
                scope.TeacherId == teacherId && scope.CourseId == courseId
            )
            .Select(scope => new TeacherCourseScopeView(
                scope.TeacherId,
                scope.CourseId,
                scope.AnchorVersionId,
                scope.Revision,
                scope.Authoring,
                scope.Guidance,
                scope.Analytics,
                scope.ChangedAt
            ))
            .SingleOrDefaultAsync(ct);

    public Task<TeacherCourseScope?> LoadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<TeacherCourseScope>()
            .SingleOrDefaultAsync(
                scope =>
                    scope.TeacherId == teacherId && scope.CourseId == courseId,
                ct
            );

    public void Add(TeacherCourseScope scope) =>
        db.Set<TeacherCourseScope>().Add(scope);

    public Task<TeacherOffering?> LoadOfferingAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<TeacherOffering>()
            .SingleOrDefaultAsync(
                offering =>
                    offering.TeacherId == teacherId
                    && offering.CourseId == courseId,
                ct
            );

    public async Task<
        IReadOnlyList<TeacherCourseChoice>
    > ReadGuidanceCoursesAsync(Guid teacherId, CancellationToken ct) =>
        await db
            .CourseVersions.AsNoTracking()
            .Where(version =>
                (
                    version.AuthorId == teacherId
                    || db.Set<TeacherCourseScope>()
                        .Any(scope =>
                            scope.TeacherId == teacherId
                            && scope.CourseId == version.CourseId
                            && scope.Guidance
                        )
                )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == version.CourseId
                    && other.AuthorId != version.AuthorId
                )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == version.CourseId
                    && other.Number > version.Number
                )
            )
            .OrderBy(version => version.Title)
            .ThenBy(version => version.CourseId)
            .Take(100)
            .Select(version => new TeacherCourseChoice(
                version.CourseId,
                version.Title
            ))
            .ToArrayAsync(ct);
}
