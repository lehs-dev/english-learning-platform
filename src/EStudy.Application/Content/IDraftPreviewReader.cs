using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

// Read-only port: no unit of work, enrollment or session dependencies.
public interface IDraftPreviewReader
{
    Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    ) => Task.FromResult(version.AuthorId == actor.Id);
}
