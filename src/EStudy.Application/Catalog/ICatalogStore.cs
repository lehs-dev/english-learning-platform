using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public interface ICatalogStore
{
    Task<Topic?> TopicAsync(long id, CancellationToken ct);
    Task<IReadOnlyDictionary<long, long?>> ParentsAsync(CancellationToken ct);
    Task<Asset?> AssetAsync(long id, CancellationToken ct);
    Task<bool> AccessibleAsync(
        Guid learner,
        long attemptId,
        long assetId,
        CancellationToken ct
    );
    void Add(Topic topic);
    void Add(Asset asset);
}
