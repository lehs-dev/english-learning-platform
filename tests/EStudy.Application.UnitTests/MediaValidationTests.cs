using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Media;

namespace EStudy.Application.UnitTests;

public sealed class MediaValidationTests
{
    // Synthetic bytes; this is a test double for an inspector, not a production decoder.
    private sealed class TestInspector : IMediaFormatInspector
    {
        public Task<string?> InspectAsync(Stream stream, CancellationToken ct) =>
            Task.FromResult<string?>(stream.ReadByte() == 42 ? "test/synthetic" : null);
    }
    private static readonly IReadOnlySet<string> Allowed = new HashSet<string> { "test/synthetic" };

    [Theory]
    [InlineData(42, "image/png")]
    [InlineData(43, "test/synthetic")]
    public async Task RejectsTypeMismatchOrInvalidBytes(int value, string claimed)
    {
        using var stream = new MemoryStream([(byte)value]);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            MediaValidation.VerifyAsync(stream, claimed, 1, Allowed, new TestInspector(), default));
        Assert.Equal(415, ex.Status);
    }

    [Fact]
    public async Task CountsActualBytesAndRejectsOversize()
    {
        using var stream = new MemoryStream([42, 0]);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            MediaValidation.VerifyAsync(stream, "test/synthetic", 1, Allowed, new TestInspector(), default));
        Assert.Equal(413, ex.Status);
    }

    [Fact]
    public async Task AcceptsExactLimitAndReturnsRepeatableIdentity()
    {
        using var stream = new MemoryStream([42]);
        var first = await MediaValidation.VerifyAsync(stream, "test/synthetic", 1, Allowed, new TestInspector(), default);
        var retry = await MediaValidation.VerifyAsync(stream, "test/synthetic", 1, Allowed, new TestInspector(), default);
        Assert.Equal(first, retry);
        Assert.Equal(1L, first.ByteLength);
        Assert.Equal(64, first.ContentHash.Length);
    }

    [Fact]
    public async Task PolicyWithoutAllowlistFailsClosed()
    {
        using var stream = new MemoryStream([42]);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            MediaValidation.VerifyAsync(stream, "test/synthetic", 1, new HashSet<string>(), new TestInspector(), default));
        Assert.Equal(503, ex.Status);
    }

    [Fact]
    public void AttachmentPreconditionsRejectWrongOwnerPendingAndLockedVersion()
    {
        var actor = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
        var foreign = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), actor.Id, "Test", ProficiencyLevel.A1, Guid.NewGuid());
        course.AddLesson(Guid.NewGuid(), "Lesson", "Synthetic", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        var block = course.Lessons[0].Blocks[0];
        var asset = MediaAsset.RegisterPendingScan(Guid.NewGuid(), actor.Id, "private/test",
            new string('a', 64), "test/synthetic", 1, "test-only", "Original synthetic fixture",
            "EStudy test fixture", DateTimeOffset.UnixEpoch, Guid.NewGuid());
        Assert.Equal(404, Assert.Throws<UseCaseException>(() => MediaAccess.RequireOwnerRead(foreign, asset)).Status);
        Assert.Equal(409, Assert.Throws<UseCaseException>(() =>
            MediaAccess.RequireAttach(actor, course, block.Id, course.Revision, asset)).Status);
        asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        MediaAccess.RequireAttach(actor, course, block.Id, course.Revision, asset);
        Assert.Equal(404, Assert.Throws<UseCaseException>(() => MediaAccess.RequireAttach(actor, course, Guid.NewGuid(), course.Revision, asset)).Status);
        var round = Guid.NewGuid();
        course.SubmitForReview(Guid.NewGuid(), round, DateTimeOffset.UnixEpoch);
        Assert.Equal(409, Assert.Throws<UseCaseException>(() =>
            MediaAccess.RequireAttach(actor, course, block.Id, course.Revision, asset)).Status);
        var reviewer = Guid.NewGuid();
        course.Approve(reviewer, Guid.NewGuid(), DateTimeOffset.UnixEpoch, round);
        course.Publish(reviewer, DateTimeOffset.UnixEpoch, Guid.NewGuid(), round);
        Assert.Equal(409, Assert.Throws<UseCaseException>(() =>
            MediaAccess.RequireAttach(actor, course, block.Id, course.Revision, asset)).Status);
        asset.Quarantine(Guid.NewGuid());
        Assert.Equal(409, Assert.Throws<UseCaseException>(() => MediaAccess.RequireOwnerRead(actor, asset)).Status);
    }
}
