using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class EnrollmentTests
{
    [Fact]
    public void CreateStartsActiveWithGivenTimestamp()
    {
        var now = DateTimeOffset.UnixEpoch;
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(now, enrollment.EnrolledAt);
        Assert.Null(enrollment.EndedAt);
    }

    [Fact]
    public void CreateRejectsEmptyIdentifiers()
    {
        Assert.Throws<DomainException>(() =>
            Enrollment.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Throws<DomainException>(() =>
            Enrollment.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Throws<DomainException>(() =>
            Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Throws<DomainException>(() =>
            Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, DateTimeOffset.UnixEpoch));
    }
}
