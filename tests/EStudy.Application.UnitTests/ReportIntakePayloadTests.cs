using EStudy.Application.Common;
using EStudy.Application.Governance;

namespace EStudy.Application.UnitTests;

public sealed class ReportIntakePayloadTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MissingReasonIsRejected(string? reason)
    {
        Assert.Equal("reports.invalid_reason", Assert.Throws<UseCaseException>(() =>
            ReportIntakePayload.CreateForCourse(Guid.NewGuid(), Guid.NewGuid(), reason)).Code);
    }

    [Fact]
    public void LengthAndUnicodeAreValidated()
    {
        var target = Guid.NewGuid();
        var key = Guid.NewGuid();
        Assert.Equal(2000, ReportIntakePayload.CreateForCourse(target, key, new string('x', 2000)).Reason.Length);
        Assert.Equal("reports.invalid_reason", Assert.Throws<UseCaseException>(() =>
            ReportIntakePayload.CreateForCourse(target, key, new string('x', 2001))).Code);
        Assert.Equal("reports.invalid_reason", Assert.Throws<UseCaseException>(() =>
            ReportIntakePayload.CreateForCourse(target, key, new string((char)0xD800, 1))).Code);
    }

    [Fact]
    public void CanonicalHashIgnoresOuterWhitespaceAndRequestKeyButBindsTargetAndReason()
    {
        var target = Guid.NewGuid();
        var key = Guid.NewGuid();
        var first = ReportIntakePayload.CreateForCourse(target, key, "  Nội dung sai  ");
        var replay = ReportIntakePayload.CreateForCourse(target, key, "Nội dung sai");
        var otherKey = ReportIntakePayload.CreateForCourse(target, Guid.NewGuid(), "Nội dung sai");
        var otherTarget = ReportIntakePayload.CreateForCourse(Guid.NewGuid(), key, "Nội dung sai");
        var otherReason = ReportIntakePayload.CreateForCourse(target, key, "Nội dung khác");
        Assert.Equal("Nội dung sai", first.Reason);
        Assert.Equal(64, first.PayloadHash.Length);
        Assert.Equal(first.PayloadHash, replay.PayloadHash);
        Assert.Equal(first.PayloadHash, otherKey.PayloadHash);
        Assert.NotEqual(first.PayloadHash, otherTarget.PayloadHash);
        Assert.NotEqual(first.PayloadHash, otherReason.PayloadHash);
    }

    [Fact]
    public void EmptyTargetOrKeyIsRejected()
    {
        Assert.Equal("reports.invalid_request", Assert.Throws<UseCaseException>(() =>
            ReportIntakePayload.CreateForCourse(Guid.Empty, Guid.NewGuid(), "Reason")).Code);
        Assert.Equal("reports.invalid_request", Assert.Throws<UseCaseException>(() =>
            ReportIntakePayload.CreateForCourse(Guid.NewGuid(), Guid.Empty, "Reason")).Code);
    }
}
