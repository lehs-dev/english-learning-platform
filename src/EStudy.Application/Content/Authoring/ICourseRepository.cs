using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public interface ICourseRepository
{
    Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    ) => Task.FromResult(version.AuthorId == actor.Id);
    Task RequireReadyMediaAsync(CourseVersion version, CancellationToken ct) =>
        Task.CompletedTask;
    Task<int?> FindLatestOwnedVersionNumberAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    );
    void Add(CourseVersion version);
    Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct);
}
