using EStudy.Domain.Common;
using EStudy.Domain.Learning;
using Xunit;

namespace EStudy.Domain.UnitTests;

public sealed class ScoringPolicyTests
{
    [Fact]
    public void ApprovalFreezesThresholdAndLifecycleIsOneWay()
    {
        var now = DateTimeOffset.UtcNow;
        var actor = Guid.NewGuid();
        var p = ScoringPolicyVersion.Create(actor, 2, 80m, now);
        p.Edit(79.123456m);
        var draftRevision = p.Revision;
        p.Approve(actor, now);
        Assert.NotEqual(draftRevision, p.Revision);
        Assert.Throws<DomainException>(() => p.Edit(99m));
        p.Activate(now);
        Assert.Equal(79.123456m, p.PassThreshold);
        p.Retire(now.AddSeconds(1));
        Assert.Throws<DomainException>(() => p.Activate(now.AddSeconds(2)));
        Assert.Equal(ScoringPolicyStatus.Retired, p.Status);
    }

    [Theory]
    [InlineData("-0.000001")]
    [InlineData("100.000001")]
    [InlineData("79.1234567")]
    public void InvalidPrecisionOrRangeIsRejected(string value)
    {
        Assert.Throws<DomainException>(() => ScoringPolicyVersion.Create(Guid.NewGuid(), 2, decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), DateTimeOffset.UtcNow));
    }
}
