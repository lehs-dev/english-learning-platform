using EStudy.Application.Media;
using EStudy.Domain.Media;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlMediaAssetStore(StudyDbContext db) : IMediaAssetStore
{
    public Task<MediaAsset?> ReadAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    ) =>
        ownerId is Guid owner
            ? db.Set<MediaAsset>()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == owner, ct)
            : db.Set<MediaAsset>()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<MediaAsset?> FindAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    ) =>
        ownerId is Guid owner
            ? db.Set<MediaAsset>()
                .SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == owner, ct)
            : db.Set<MediaAsset>().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<MediaAsset?> FindByObjectKeyAsync(
        string key,
        CancellationToken ct
    ) => db.Set<MediaAsset>().SingleOrDefaultAsync(x => x.ObjectKey == key, ct);

    public async Task AddAsync(
        MediaAsset asset,
        VerifiedMedia verified,
        Stream staged,
        CancellationToken ct
    )
    {
        var payload = await PrivateMediaPayload.CaptureAsync(
            asset,
            verified,
            staged,
            ct
        );
        db.Set<MediaAsset>().Add(asset);
        db.Set<PrivateMediaPayload>().Add(payload);
    }

    public async Task<byte[]?> ReadForScanAsync(
        MediaAsset asset,
        CancellationToken ct
    ) =>
        (
            await db.Set<PrivateMediaPayload>()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.AssetId == asset.Id, ct)
        )?.ReadForScan(asset);

    public async Task<byte[]?> ReadVerifiedAsync(
        MediaAsset asset,
        CancellationToken ct
    ) =>
        (
            await db.Set<PrivateMediaPayload>()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.AssetId == asset.Id, ct)
        )?.ReadVerified(asset);
}
