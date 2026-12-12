using EStudy.Domain.Media;

namespace EStudy.Application.Media;

public interface IMediaAssetStore
{
    Task<MediaAsset?> ReadAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    );
    Task<MediaAsset?> FindAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    );
    Task<MediaAsset?> FindByObjectKeyAsync(string key, CancellationToken ct);
    Task AddAsync(
        MediaAsset asset,
        VerifiedMedia verified,
        Stream staged,
        CancellationToken ct
    );
    Task<byte[]?> ReadForScanAsync(MediaAsset asset, CancellationToken ct);
    Task<byte[]?> ReadVerifiedAsync(MediaAsset asset, CancellationToken ct);
}
