using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DraftPreviewReader(
    StudyDbContext db,
    ICourseRepository courses
) : IDraftPreviewReader
{
    public Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    ) => courses.CanAuthorAsync(version, actor, ct);

    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) =>
        db
            .CourseVersions.AsNoTracking()
            .AsSingleQuery()
            .Include(c => c.Lessons)
                .ThenInclude(l => l.Blocks)
                    .ThenInclude(b => b.Exercise)
            .Include(c => c.Lessons)
                .ThenInclude(l => l.Blocks)
                    .ThenInclude(b => b.Video)
            .SingleOrDefaultAsync(c => c.Id == id, ct);
}
