using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class SessionPauseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(119999, false)]
    [InlineData(120000, true)]
    [InlineData(120001, true)]
    public void IdleBoundaryUsesServerDeadline(int elapsedMilliseconds, bool pauses)
    {
        var session = Create();
        var originalRevision = session.Revision;
        var revision = Guid.NewGuid();
        Assert.Equal(pauses, session.AutoPauseIfIdle(Now.AddMilliseconds(elapsedMilliseconds), revision));
        Assert.Equal(pauses ? SessionStatus.Paused : SessionStatus.Active, session.Status);
        Assert.Equal(pauses ? Now.AddSeconds(120) : (DateTimeOffset?)null, session.PausedAt);
        Assert.Equal(Now, session.LastActivityAt);
        Assert.Equal(pauses ? revision : originalRevision, session.Revision);
        Assert.Null(session.EndedAt);
        Assert.True(session.IsOpen);
    }

    [Fact]
    public void ManualPauseAndExplicitResumePreserveIdentityAndSnapshot()
    {
        var session = Create();
        var id = session.Id;
        var revision = Guid.NewGuid();
        Assert.True(session.Pause(Now.AddSeconds(10), revision));
        Assert.Equal(revision, session.Revision);
        Assert.False(session.Pause(Now.AddSeconds(20), Guid.NewGuid()));
        Assert.Equal(Now.AddSeconds(10), session.PausedAt);
        Assert.Equal(Now, session.LastActivityAt);
        Assert.True(session.Resume(Now.AddMinutes(10), Guid.NewGuid()));
        Assert.Equal(SessionStatus.Active, session.Status);
        Assert.Equal(Now.AddMinutes(10), session.LastActivityAt);
        Assert.Null(session.PausedAt);
        Assert.False(session.Resume(Now.AddMinutes(11), Guid.NewGuid()));
        Assert.Equal(Now.AddMinutes(10), session.LastActivityAt);
        Assert.Equal(id, session.Id);
        Assert.Equal(SessionMode.Test, session.Mode);
        Assert.Equal(80m, session.EffectivePassThreshold);
        Assert.Equal("Greetings", session.LessonTitle);
        Assert.Equal("Say hello", session.LessonInstruction);
        Assert.Equal(0, session.Cursor);
    }

    [Fact]
    public void ManualPauseAfterDeadlineUsesIdleDeadline()
    {
        var session = Create();
        Assert.True(session.Pause(Now.AddMinutes(5), Guid.NewGuid()));
        Assert.Equal(Now.AddSeconds(120), session.PausedAt);
        Assert.Equal(Now, session.LastActivityAt);
    }

    [Fact]
    public void AbandonedSessionCannotPauseOrResume()
    {
        var session = Create();
        session.Abandon(Now.AddSeconds(10), Guid.NewGuid());
        var revision = session.Revision;
        Assert.False(session.AutoPauseIfIdle(Now.AddMinutes(5), Guid.NewGuid()));
        Assert.Throws<DomainException>(() => session.Pause(Now.AddMinutes(5), Guid.NewGuid()));
        Assert.Throws<DomainException>(() => session.Resume(Now.AddMinutes(5), Guid.NewGuid()));
        Assert.Equal(SessionStatus.Abandoned, session.Status);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(Now.AddSeconds(10), session.EndedAt);
    }

    [Fact]
    public void AcceptedActivityMovesDeadlineButPollDoesNot()
    {
        var session = Create();
        var revision = Guid.NewGuid();
        session.RecordAcceptedActivity(Now.AddSeconds(90), revision);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(Now.AddSeconds(90), session.LastActivityAt);
        Assert.False(session.AutoPauseIfIdle(Now.AddSeconds(120), Guid.NewGuid()));
        Assert.Equal(Now.AddSeconds(90), session.LastActivityAt);
        Assert.True(session.AutoPauseIfIdle(Now.AddSeconds(210), Guid.NewGuid()));
        Assert.Throws<DomainException>(() => session.RecordAcceptedActivity(Now.AddSeconds(211), Guid.NewGuid()));
        Assert.Equal(Now.AddSeconds(90), session.LastActivityAt);
        Assert.Equal(Now.AddSeconds(210), session.PausedAt);
    }

    [Fact]
    public void ExpiredActivityCannotRefreshBeforeGuard()
    {
        var session = Create();
        var revision = session.Revision;
        Assert.Throws<DomainException>(() => session.RecordAcceptedActivity(Now.AddSeconds(120), Guid.NewGuid()));
        Assert.Equal(revision, session.Revision);
        Assert.Equal(Now, session.LastActivityAt);
    }

    private static Session Create() => Session.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), SessionMode.Test, "Greetings", "Say hello", "key", "hash", 80m, Guid.NewGuid(), Now);
}
