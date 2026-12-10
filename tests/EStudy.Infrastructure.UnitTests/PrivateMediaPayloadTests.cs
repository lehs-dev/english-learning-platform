using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Media;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Persistence;

namespace EStudy.Infrastructure.UnitTests;

public sealed class PrivateMediaPayloadTests
{
    private static readonly byte[] Fixture = [1, 2, 3, 4, 5];

    private static (MediaAsset Asset, VerifiedMedia Verified) Metadata()
    {
        var hash = Convert.ToHexString(SHA256.HashData(Fixture)).ToLowerInvariant();
        var asset = MediaAsset.RegisterPendingScan(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid().ToString("N"),
            hash, "video/webm", Fixture.Length, "test-only", "Synthetic fixture", "EStudy fixture",
            DateTimeOffset.UnixEpoch, Guid.NewGuid());
        return (asset, new VerifiedMedia(asset.MimeType, asset.ByteLength, hash));
    }

    [Fact]
    public async Task PendingAndQuarantinedBytesAreNeverReturnedAndReadyReadIsDetached()
    {
        var (asset, verified) = Metadata();
        using var stream = new MemoryStream(Fixture.ToArray());
        var payload = await PrivateMediaPayload.CaptureAsync(asset, verified, stream, default);
        Assert.Null(payload.ReadVerified(asset));
        asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        var read = Assert.IsType<byte[]>(payload.ReadVerified(asset));
        Assert.Equal(Fixture, read);
        read[0] = 0;
        Assert.Equal(Fixture, payload.ReadVerified(asset));
        asset.Quarantine(Guid.NewGuid());
        Assert.Null(payload.ReadVerified(asset));
    }

    [Fact]
    public async Task ActualBytesAreRecheckedAfterInspection()
    {
        var (asset, verified) = Metadata();
        foreach (var bytes in new[] { new byte[] {1,2,3,4}, new byte[] {1,2,3,4,6}, new byte[] {1,2,3,4,5,6} })
        {
            using var stream = new MemoryStream(bytes);
            await Assert.ThrowsAsync<UseCaseException>(() => PrivateMediaPayload.CaptureAsync(asset, verified, stream, default));
        }
        using var same = new MemoryStream(Fixture);
        await Assert.ThrowsAsync<UseCaseException>(() => PrivateMediaPayload.CaptureAsync(asset,
            verified with { MimeType = "text/plain" }, same, default));
    }

    [Fact]
    public async Task WrongAssetAndCorruptionFailClosed()
    {
        var (asset, verified) = Metadata();
        using var stream = new MemoryStream(Fixture);
        var payload = await PrivateMediaPayload.CaptureAsync(asset, verified, stream, default);
        asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        var (other, _) = Metadata();
        other.RecordCleanScan(other.ContentHash, Guid.NewGuid());
        Assert.Null(payload.ReadVerified(other));
        // Simulate corrupted private persistence, not an ordinary mutation API.
        payload.Bytes[0] = 0;
        Assert.Null(payload.ReadVerified(asset));
    }
}
