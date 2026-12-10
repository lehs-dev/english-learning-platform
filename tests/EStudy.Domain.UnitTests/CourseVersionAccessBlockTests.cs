using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.UnitTests;

public sealed class CourseVersionAccessBlockTests
{
    [Fact]
    public void AccessBlockDoesNotModifyThePublishedSnapshotAndReplayBindsExactIntent()
    {
        var version = Draft();
        Publish(version);
        var revision = version.Revision;
        var actor = Guid.NewGuid();
        var block = CourseVersionAccessBlock.TakeDown(Guid.NewGuid(), version, revision, actor, "request", " Rights review ", DateTimeOffset.UnixEpoch);
        Assert.Equal(PublicationStatus.Published, version.Status);
        Assert.Equal(revision, version.Revision);
        Assert.Equal(ContentAccessBlockKind.EmergencyTakedown, block.Kind);
        Assert.True(block.IsReplay(actor, revision, "request", "Rights review"));
        Assert.False(block.IsReplay(Guid.NewGuid(), revision, "request", "Rights review"));
        Assert.False(block.IsReplay(actor, revision, "request", "Other reason"));
    }

    [Fact]
    public void TakeDownRejectsDraftStaleRevisionAndBlankReason()
    {
        var version = Draft();
        var actor = Guid.NewGuid();
        DomainException Reject(Guid revision, string reason) => Assert.Throws<DomainException>(() =>
            CourseVersionAccessBlock.TakeDown(Guid.NewGuid(), version, revision, actor, "request", reason, DateTimeOffset.UnixEpoch));
        Assert.Equal("content.version_not_published", Reject(version.Revision, "Rights review").Code);
        Publish(version);
        Assert.Equal("content.stale_revision", Reject(Guid.NewGuid(), "Rights review").Code);
        Assert.Equal("content.invalid_takedown_reason", Reject(version.Revision, "  ").Code);
    }

    private static CourseVersion Draft() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Travel", ProficiencyLevel.A1, Guid.NewGuid());

    private static void Publish(CourseVersion version)
    {
        version.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        version.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        version.Approve(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        version.Publish(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid());
    }
}
