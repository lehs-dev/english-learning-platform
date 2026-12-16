using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class StudioCourseQueries(StudyDbContext db)
    : IStudioCourseQueries
{
    public async Task<IReadOnlyList<CourseDto>> OwnAsync(
        Guid authorId,
        CancellationToken ct
    )
    {
        var rows = await ReadAsync(
            db.CourseVersions.Where(c =>
                c.AuthorId == authorId
                || (
                    TeacherAccessQuery
                        .EligibleTeachers(
                            db,
                            Permissions.ManageOwnTeacherProfile
                        )
                        .Contains(authorId)
                    && db.Set<TeacherCourseScope>()
                        .Any(scope =>
                            scope.TeacherId == authorId
                            && scope.CourseId == c.CourseId
                            && scope.Authoring
                        )
                    && !db.CourseVersions.Any(other =>
                        other.CourseId == c.CourseId
                        && (
                            other.AuthorId != c.AuthorId
                            || !other.ContributorProvenanceComplete
                        )
                    )
                )
            ),
            ct
        );
        var publishedIds = rows.Where(version =>
                version.Status is "Published" or "Archived"
            )
            .Select(version => version.Id)
            .ToArray();
        if (publishedIds.Length == 0)
            return rows;
        var publications = await db
            .CourseVersions.AsNoTracking()
            .Where(version => publishedIds.Contains(version.Id))
            .Select(version => new
            {
                version.Id,
                version.AuthorId,
                Active = db.Set<PublicationWindow>()
                    .Any(window =>
                        window.CourseVersionId == version.Id
                        && window.EndedAt == null
                    ),
                Blocked = db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id),
            })
            .ToDictionaryAsync(version => version.Id, ct);
        return rows.Select(row =>
            {
                if (!publications.TryGetValue(row.Id, out var publication))
                    return row;
                return row with
                {
                    PublicationState =
                        publication.Blocked ? "Hidden"
                        : row.Status == "Published" && !publication.Active
                            ? "Superseded"
                        : row.Status,
                    CanArchive =
                        row.Status == "Published"
                        && publication.AuthorId == authorId
                        && publication.Active
                        && !publication.Blocked,
                };
            })
            .ToArray();
    }

    public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) =>
        ReadAsync(
            db.CourseVersions.Where(course =>
                course.Status == PublicationStatus.InReview
                || course.Status == PublicationStatus.Approved
            ),
            ct
        );

    private static async Task<IReadOnlyList<CourseDto>> ReadAsync(
        IQueryable<CourseVersion> source,
        CancellationToken ct
    )
    {
        var rows = await source
            .AsNoTracking()
            .OrderBy(course => course.Title)
            .ThenBy(course => course.Id)
            .Take(50)
            .Include(course => course.Lessons)
            .Include(course => course.Sections)
                .ThenInclude(section => section.Lessons)
                    .ThenInclude(lesson => lesson.Blocks)
                        .ThenInclude(block => block.Exercise)
            .Include(course => course.Topics)
            .ToListAsync(ct);
        return rows.Select(CourseProjection.ToDto).ToArray();
    }
}
