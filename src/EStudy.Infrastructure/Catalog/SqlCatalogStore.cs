using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Catalog;

internal sealed class SqlCatalogStore(PlatformDbContext db) : ICatalogStore
{
    public Task<Topic?> TopicAsync(long id, CancellationToken ct) =>
        db.Set<Topic>().SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyDictionary<long, long?>> ParentsAsync(
        CancellationToken ct
    ) =>
        await db.Set<Topic>()
            .AsNoTracking()
            .Select(t => new { t.Id, t.ParentId })
            .ToDictionaryAsync(t => t.Id, t => t.ParentId, ct);

    public Task<Asset?> AssetAsync(long id, CancellationToken ct) =>
        db.Set<Asset>().SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> AccessibleAsync(
        Guid learner,
        long attemptId,
        long assetId,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<int>(
                $"""
SELECT 1 AS [Value] FROM study.vAccessibleAttempts AS a WITH (HOLDLOCK)
JOIN catalog.Blocks AS b ON b.VersionId=a.VersionId
WHERE a.AttemptId={attemptId} AND a.LearnerId={learner} AND b.AssetId={assetId}
"""
            )
            .AnyAsync(ct);

    public void Add(Topic topic) => db.Add(topic);

    public void Add(Asset asset) => db.Add(asset);
}
