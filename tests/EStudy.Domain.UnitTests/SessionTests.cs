using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class SessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateRejectsInvalidMode()
    {
        var ex = Assert.Throws<DomainException>(() => Create(mode: (SessionMode)99));
        Assert.Equal("learning.invalid_mode", ex.Code);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void CreateRejectsThresholdOutOfRange(decimal threshold)
    {
        var ex = Assert.Throws<DomainException>(() => Create(threshold: threshold));
        Assert.Equal("learning.invalid_threshold", ex.Code);
    }

    [Fact]
    public void CreateRejectsEmptyRequestKey()
    {
        var ex = Assert.Throws<DomainException>(() => Create(requestKey: " "));
        Assert.Equal("learning.invalid_request_key", ex.Code);
    }

    [Fact]
    public void CreateSetsActiveWithSnapshot()
    {
        var session = Create();
        Assert.Equal(SessionStatus.Active, session.Status);
        Assert.Equal(0, session.Cursor);
        Assert.Equal(80m, session.EffectivePassThreshold);
        Assert.Equal(ThresholdSource.Global, session.ThresholdSource);
        Assert.Equal("Greetings", session.LessonTitle);
        Assert.Equal("Say hello", session.LessonInstruction);
        Assert.Equal(Now, session.StartedAt);
        Assert.True(session.IsOpen);
    }

    [Fact]
    public void AbandonClosesOpenSession()
    {
        var session = Create();
        var at = Now.AddMinutes(5);
        var revision = Guid.NewGuid();
        session.Abandon(at, revision);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(SessionStatus.Abandoned, session.Status);
        Assert.Equal(at, session.EndedAt);
        Assert.Null(session.PausedAt);
        Assert.False(session.IsOpen);
    }

    [Fact]
    public void AbandonTwiceThrows()
    {
        var session = Create();
        session.Abandon(Now, Guid.NewGuid());
        var ex = Assert.Throws<DomainException>(() => session.Abandon(Now, Guid.NewGuid()));
        Assert.Equal("learning.session_not_open", ex.Code);
    }

    private static Session Create(SessionMode mode = SessionMode.Test, decimal threshold = 80m, string requestKey = "key-1") =>
        Session.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), mode,
            "Greetings", "Say hello", requestKey, "hash", threshold, Guid.NewGuid(), Now);
}
