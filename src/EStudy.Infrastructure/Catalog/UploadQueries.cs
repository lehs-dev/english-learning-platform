using EStudy.Application.Catalog;
using EStudy.Infrastructure.Media;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace EStudy.Infrastructure.Catalog;

internal sealed class UploadQueries(PlatformDbContext db) : IUploadQueries
{
    public async Task<(bool Valid, int? DurationMs)> InspectAsync(
        string mime,
        byte[] bytes,
        CancellationToken ct
    )
    {
        if (mime is "image/png" or "image/jpeg" or "image/webp")
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (
                codec == null
                || codec.Info.Width * (long)codec.Info.Height > 16000000
            )
                return (false, null);
            var type = codec.EncodedFormat switch
            {
                SKEncodedImageFormat.Jpeg => "image/jpeg",
                SKEncodedImageFormat.Png => "image/png",
                SKEncodedImageFormat.Webp => "image/webp",
                _ => "",
            };
            if (mime != type)
                return (false, null);
            using var bitmap = SKBitmap.Decode(bytes);
            return (bitmap != null, null);
        }
        if (
            mime
            is not (
                "audio/mpeg"
                or "audio/wav"
                or "audio/webm"
                or "video/mp4"
                or "video/webm"
            )
        )
            return (false, null);
        using var stream = new MemoryStream(bytes, false);
        var inspector = new LocalMediaInspector(mime, true);
        var valid = await inspector.InspectAsync(stream, ct) == mime;
        return (valid, inspector.DurationMs);
    }

    public Task SaveAsync(
        long id,
        string mime,
        byte[] bytes,
        CancellationToken ct
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT catalog.Uploads(AssetId,Mime,Bytes) VALUES({id},{mime},{bytes})",
            ct
        );

    public Task<AssetContent?> ReadAsync(long id, CancellationToken ct) =>
        db
            .Database.SqlQuery<AssetContent>(
                $"SELECT u.Bytes,u.Mime FROM catalog.Uploads u JOIN catalog.Assets a ON a.Id=u.AssetId WHERE a.Id={id} AND a.State='Ready'"
            )
            .SingleOrDefaultAsync(ct);
}
