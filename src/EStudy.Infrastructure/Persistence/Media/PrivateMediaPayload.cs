using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Media;
using EStudy.Domain.Media;

namespace EStudy.Infrastructure.Persistence;

// Development-only bounded private object bytes, stored in the same SQL
// transaction as the immutable metadata. No public paths or overwrite API.
// The operator must authorize ingestion and a trusted scan separately.
internal sealed class PrivateMediaPayload
{
    internal const int MaxBytes = StudyMediaPolicy.MaxAudioVideoBytes;

    private PrivateMediaPayload() { }

    public Guid AssetId { get; private set; }
    public byte[] Bytes { get; private set; } = null!;

    internal static async Task<PrivateMediaPayload> CaptureAsync(
        MediaAsset asset,
        VerifiedMedia verified,
        Stream staging,
        CancellationToken ct
    )
    {
        if (
            asset.Status != MediaStatus.PendingScan
            || asset.ByteLength != verified.ByteLength
            || asset.ByteLength is < 1 or > MaxBytes
            || asset.MimeType != verified.MimeType
            || !string.Equals(
                asset.ContentHash,
                verified.ContentHash,
                StringComparison.OrdinalIgnoreCase
            )
            || !staging.CanRead
            || !staging.CanSeek
        )
            throw Invalid();
        staging.Position = 0;
        var bytes = new byte[checked((int)asset.ByteLength)];
        try
        {
            await staging.ReadExactlyAsync(bytes.AsMemory(), ct);
        }
        catch (EndOfStreamException)
        {
            throw Invalid();
        }
        var extra = new byte[1];
        if (
            await staging.ReadAsync(extra.AsMemory(), ct) != 0
            || !Matches(asset, bytes)
        )
            throw Invalid();
        return new PrivateMediaPayload { AssetId = asset.Id, Bytes = bytes };
    }

    // Read a detached copy after entitlement and current Ready checks. Missing
    // or corrupt bytes are unavailable, never silently replaced.
    internal byte[]? ReadVerified(MediaAsset asset) =>
        AssetId == asset.Id
        && asset.Status == MediaStatus.Ready
        && Matches(asset, Bytes)
            ? Bytes.ToArray()
            : null;

    internal byte[]? ReadForScan(MediaAsset asset) =>
        AssetId == asset.Id
        && asset.Status == MediaStatus.PendingScan
        && Matches(asset, Bytes)
            ? Bytes.ToArray()
            : null;

    private static bool Matches(MediaAsset asset, byte[] bytes) =>
        bytes.LongLength == asset.ByteLength
        && bytes.Length is > 0 and <= MaxBytes
        && string.Equals(
            Convert.ToHexString(SHA256.HashData(bytes)),
            asset.ContentHash,
            StringComparison.OrdinalIgnoreCase
        );

    private static UseCaseException Invalid() =>
        new(
            409,
            "media.bytes_changed",
            "Verified media bytes no longer match."
        );
}
