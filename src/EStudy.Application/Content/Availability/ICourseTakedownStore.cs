using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public interface ICourseTakedownStore
{
    Task<CourseVersionAccessBlock?> FindBlockAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<PublishedVersionItem>> ReadPublishedAsync(
        string? search,
        int offset,
        int take,
        CancellationToken ct
    );
    void AddWithAudit(CourseVersionAccessBlock block);
    void RemoveWithAudit(
        CourseVersionAccessBlock block,
        Guid actorId,
        DateTimeOffset restoredAt,
        string reason
    );
}
