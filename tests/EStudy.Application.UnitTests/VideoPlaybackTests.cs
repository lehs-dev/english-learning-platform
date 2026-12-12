using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;

namespace EStudy.Application.UnitTests;

public sealed class VideoPlaybackTests
{
    private static readonly Guid Learner = Guid.NewGuid();
    private static readonly Guid Enrollment = Guid.NewGuid();
    private static readonly Guid Version = Guid.NewGuid();
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly Guid Session = Guid.NewGuid();
    private static readonly Guid Block = Guid.NewGuid();
    private static Actor ActorFor(Guid id) => new(id, new HashSet<string>());
    private static VideoResource Resource() => new(Guid.NewGuid(), "Ready", true,
        DateTimeOffset.UnixEpoch, "Test-only", "Original synthetic fixture",
        "EStudy test fixture", "en", "US");
    private static VideoReadSnapshot Snapshot() =>
        new(Version, Lesson, Block, Resource(), Resource(), Resource(), "Synthetic test transcript");

    [Fact]
    public async Task ReadyReturnsScopedPathsAndSeparateLanguageAccentAttribution()
    {
        var store = new Store();
        var dto = await new VideoPlaybackUseCase(store, store).GetAsync(ActorFor(Learner), Session, Block, default);
        Assert.Equal("Ready", dto.State);
        Assert.Equal("en", dto.LanguageCode);
        Assert.Equal("US", dto.Accent);
        Assert.Equal("Test-only", dto.LicenseCode);
        Assert.Equal("EStudy test fixture", dto.Attribution);
        Assert.Equal("EStudy test fixture", dto.CaptionAttribution);
        Assert.Equal("EStudy test fixture", dto.TranscriptAttribution);
        Assert.Equal("Synthetic test transcript", dto.Transcript);
        Assert.Equal($"/api/v1/sessions/{Session:D}/video/{Block:D}/content", dto.VideoUrl);
        Assert.Equal($"/api/v1/sessions/{Session:D}/video/{Block:D}/captions", dto.CaptionsUrl);
        Assert.Equal(1, store.Reads);
    }

    [Fact]
    public async Task ExplicitlyOptionalCompanionsAllowPrimaryWithoutFallingBackFromBlockedAssets()
    {
        var snapshot = Snapshot() with
        {
            AllowMissingCompanions = true,
            Captions = null,
            Transcript = null,
            Kind = "audio"
        };
        var store = new Store { Value = snapshot };
        var dto = await new VideoPlaybackUseCase(store, store).GetAsync(ActorFor(Learner), Session, Block, default);
        Assert.Equal("Ready", dto.State);
        Assert.Equal("audio", dto.Kind);
        Assert.Equal($"/api/v1/sessions/{Session:D}/video/{Block:D}/content", dto.VideoUrl);
        Assert.Null(dto.CaptionsUrl);
        Assert.Null(dto.Transcript);

        var blocked = new Store { Value = snapshot with { Captions = Resource() with { Status = "Quarantined" } } };
        AssertUnavailable(await new VideoPlaybackUseCase(blocked, blocked).GetAsync(ActorFor(Learner), Session, Block, default));
    }

    [Theory]
    [InlineData("PendingScan")]
    [InlineData("Quarantined")]
    [InlineData("Retired")]
    [InlineData("Unknown")]
    public async Task NonReadyResourceNeverDisclosesMedia(string status)
    {
        var ready = Snapshot();
        foreach (var snapshot in new[] {
            ready with { Video = Resource() with { Status = status } },
            ready with { Captions = Resource() with { Status = status } },
            ready with { Transcript = Resource() with { Status = status } } })
        {
            var store = new Store { Value = snapshot };
            AssertUnavailable(await new VideoPlaybackUseCase(store, store)
                .GetAsync(ActorFor(Learner), Session, Block, default));
        }
    }

    [Fact]
    public async Task MissingRightsLanguageOrAccessibilityFailsClosed()
    {
        var ready = Snapshot();
        foreach (var snapshot in new[] {
            ready with { Video = null },
            ready with { Captions = null },
            ready with { Transcript = null },
            ready with { TranscriptText = " " },
            ready with { Video = Resource() with { RightsApproved = false } },
            ready with { Video = Resource() with { RightsConfirmedAt = null } },
            ready with { Video = Resource() with { LicenseCode = null } },
            ready with { Captions = Resource() with { LicenseEvidence = null } },
            ready with { Transcript = Resource() with { Attribution = null } },
            ready with { Video = Resource() with { LanguageCode = null } },
            ready with { Captions = Resource() with { LanguageCode = "vi" } } })
        {
            var store = new Store { Value = snapshot };
            AssertUnavailable(await new VideoPlaybackUseCase(store, store)
                .GetAsync(ActorFor(Learner), Session, Block, default));
        }
    }

    [Fact]
    public async Task GuestAndForeignLearnerNeverQueryAssets()
    {
        var store = new Store();
        var service = new VideoPlaybackUseCase(store, store);
        Assert.Equal(401, (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.GetAsync(null, Session, Block, default))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.GetAsync(ActorFor(Guid.NewGuid()), Session, Block, default))).Status);
        Assert.Equal(0, store.Reads);
    }

    [Fact]
    public async Task DeniedEnrollmentWrongSnapshotOrBlockIsNotFound()
    {
        var ready = Snapshot();
        foreach (var snapshot in new VideoReadSnapshot?[] {
            null, ready with { CourseVersionId = Guid.NewGuid() },
            ready with { LessonId = Guid.NewGuid() }, ready with { BlockId = Guid.NewGuid() } })
        {
            var store = new Store { Value = snapshot };
            Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() =>
                new VideoPlaybackUseCase(store, store).GetAsync(ActorFor(Learner), Session, Block, default))).Status);
        }
    }

    [Theory]
    [InlineData("Completed")]
    [InlineData("Abandoned")]
    public async Task TerminalSessionDoesNotQueryAssets(string status)
    {
        var store = new Store { SessionStatus = status };
        Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() =>
            new VideoPlaybackUseCase(store, store).GetAsync(ActorFor(Learner), Session, Block, default))).Status);
        Assert.Equal(0, store.Reads);
    }

    private static void AssertUnavailable(VideoPlaybackDto dto)
    {
        Assert.Equal("Unavailable", dto.State);
        Assert.Null(dto.VideoUrl);
        Assert.Null(dto.CaptionsUrl);
        Assert.Null(dto.Transcript);
        Assert.Null(dto.Attribution);
        Assert.Null(dto.LanguageCode);
    }

    private sealed class Store : IVideoSessionQueries, IVideoPlaybackSource
    {
        public VideoReadSnapshot? Value { get; init; } = Snapshot();
        public string SessionStatus { get; init; } = "Active";
        public int Reads { get; private set; }

        public Task<VideoSessionPin?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct) =>
            Task.FromResult<VideoSessionPin?>(sessionId == Session && userId == Learner
                ? new VideoSessionPin(Session, Enrollment, Version, Lesson, SessionStatus) : null);

        public Task<VideoReadSnapshot?> ReadAuthorizedAsync(Guid actorId, Guid sessionId, Guid enrollmentId,
            Guid courseVersionId, Guid lessonId, Guid blockId, CancellationToken ct)
        {
            Reads++;
            Assert.Equal(Learner, actorId);
            Assert.Equal(Session, sessionId);
            Assert.Equal(Enrollment, enrollmentId);
            Assert.Equal(Version, courseVersionId);
            Assert.Equal(Lesson, lessonId);
            Assert.Equal(Block, blockId);
            return Task.FromResult(Value);
        }
    }
}
