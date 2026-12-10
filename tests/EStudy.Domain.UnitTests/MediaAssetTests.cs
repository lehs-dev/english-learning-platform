using EStudy.Domain.Common;
using EStudy.Domain.Media;

namespace EStudy.Domain.UnitTests;

public sealed class MediaAssetTests
{
    private static MediaAsset Asset(string evidence = "Synthetic test fixture, authored for this test") =>
        MediaAsset.RegisterPendingScan(Guid.NewGuid(), Guid.NewGuid(), "private/test-object",
            new string('a', 64), "image/png", 12, "test-only", evidence, "EStudy test fixture",
            DateTimeOffset.UnixEpoch, Guid.NewGuid());

    [Fact]
    public void MissingEvidenceIsRejected() =>
        Assert.Equal("media.license_required", Assert.Throws<DomainException>(() => Asset(" ")).Code);

    [Fact]
    public void PendingRequiresMatchingCleanScanAndReplayDoesNotChangeRevision()
    {
        var asset = Asset();
        var original = asset.Revision;
        Assert.Throws<DomainException>(asset.RequireReady);
        Assert.Throws<DomainException>(() => asset.RecordCleanScan(new string('b', 64), Guid.NewGuid()));
        Assert.Equal(original, asset.Revision);
        var readyRevision = Guid.NewGuid();
        asset.RecordCleanScan(asset.ContentHash, readyRevision);
        asset.RequireReady();
        asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        Assert.Equal(readyRevision, asset.Revision);
    }

    [Fact]
    public void QuarantineDeniesReadinessAndCannotBeReversedByLateCleanScan()
    {
        var asset = Asset();
        asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        asset.Quarantine(Guid.NewGuid());
        var revision = asset.Revision;
        Assert.Throws<DomainException>(asset.RequireReady);
        Assert.Throws<DomainException>(() => asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid()));
        Assert.Equal(MediaStatus.Quarantined, asset.Status);
        Assert.Equal(revision, asset.Revision);
    }
}
