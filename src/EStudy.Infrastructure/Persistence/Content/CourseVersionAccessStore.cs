using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseVersionAccessStore(StudyDbContext db)
    : ICourseVersionAccess,
        ICourseTakedownStore
{
    public Task<bool> IsBlockedAsync(
        Guid courseVersionId,
        CancellationToken ct
    ) =>
        db.Set<CourseVersionAccessBlock>()
            .AnyAsync(row => row.CourseVersionId == courseVersionId, ct);

    public Task<CourseVersionAccessBlock?> FindBlockAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Set<CourseVersionAccessBlock>()
            .AsNoTracking()
            .SingleOrDefaultAsync(row => row.CourseVersionId == versionId, ct);

    public async Task<IReadOnlyList<PublishedVersionItem>> ReadPublishedAsync(
        string? search,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        var query = db
            .CourseVersions.AsNoTracking()
            .Where(version => version.Status == PublicationStatus.Published);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(version =>
                EF.Functions.Collate(version.Title, "Latin1_General_100_CI_AI")
                    .Contains(search)
            );

        return await query
            .OrderByDescending(version => version.PublishedAt)
            .ThenBy(version => version.Id)
            .Skip(offset)
            .Take(take)
            .Select(version => new PublishedVersionItem(
                version.Id,
                version.Title,
                version.Number,
                version.Revision,
                db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id),
                db.Set<CourseVersionAccessBlock>()
                    .Where(block => block.CourseVersionId == version.Id)
                    .Select(block => (Guid?)block.Id)
                    .FirstOrDefault(),
                db.Set<PublicationWindow>()
                    .Any(window =>
                        window.CourseVersionId == version.Id
                        && window.EndedAt == null
                    ),
                version.ArchivedAt != null
            ))
            .ToListAsync(ct);
    }

    public void AddWithAudit(CourseVersionAccessBlock block)
    {
        db.Set<CourseVersionAccessBlock>().Add(block);
        db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(block));
    }

    public void RemoveWithAudit(
        CourseVersionAccessBlock block,
        Guid actorId,
        DateTimeOffset restoredAt,
        string reason
    )
    {
        db.Set<CourseVersionAccessBlock>().Remove(block);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    "content.restore",
                    "CourseVersion",
                    block.CourseVersionId,
                    restoredAt,
                    block.Id,
                    new
                    {
                        reason,
                        hiddenBefore = true,
                        hiddenAfter = false,
                    }
                )
            );
    }
}
