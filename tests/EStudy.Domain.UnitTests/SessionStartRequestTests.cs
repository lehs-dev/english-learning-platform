using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class SessionStartRequestTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateRejectsEmptyIdentifiers()
    {
        Assert.Throws<DomainException>(() =>
            SessionStartRequest.Create(Guid.Empty, Guid.NewGuid(), "key-1", Guid.NewGuid(), "hash", Now));
        Assert.Throws<DomainException>(() =>
            SessionStartRequest.Create(Guid.NewGuid(), Guid.Empty, "key-1", Guid.NewGuid(), "hash", Now));
        Assert.Throws<DomainException>(() =>
            SessionStartRequest.Create(Guid.NewGuid(), Guid.NewGuid(), "key-1", Guid.Empty, "hash", Now));
    }

    [Fact]
    public void CreateRejectsEmptyKeyOrHash()
    {
        Assert.Throws<DomainException>(() =>
            SessionStartRequest.Create(Guid.NewGuid(), Guid.NewGuid(), " ", Guid.NewGuid(), "hash", Now));
        Assert.Throws<DomainException>(() =>
            SessionStartRequest.Create(Guid.NewGuid(), Guid.NewGuid(), "key-1", Guid.NewGuid(), "", Now));
    }

    [Fact]
    public void CreateStoresRequestKeyAndAnswer()
    {
        var enrollmentId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var request = SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, "key-1", sessionId, "hash", Now);
        Assert.Equal(enrollmentId, request.EnrollmentId);
        Assert.Equal("key-1", request.RequestKey);
        Assert.Equal(sessionId, request.SessionId);
        Assert.Equal("hash", request.PayloadHash);
        Assert.Equal(Now, request.CreatedAt);
    }
}
