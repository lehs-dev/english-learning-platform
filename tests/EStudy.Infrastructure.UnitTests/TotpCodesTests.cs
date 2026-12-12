using System.Text;
using EStudy.Infrastructure.Identity;

namespace EStudy.Infrastructure.UnitTests;

public sealed class TotpCodesTests
{
    [Theory]
    [InlineData(59L, "287082")]
    [InlineData(1111111109L, "081804")]
    [InlineData(1111111111L, "050471")]
    [InlineData(1234567890L, "005924")]
    [InlineData(2000000000L, "279037")]
    [InlineData(20000000000L, "353130")]
    public void MatchesRfc6238Sha1TruncatedToSixDigits(long unix, string expected)
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");
        Assert.Equal(expected, TotpCodes.AtStep(secret, unix / 30));
        var now = DateTimeOffset.FromUnixTimeSeconds(unix);
        Assert.Equal(unix / 30, TotpCodes.Match(secret, expected, now, -1));
        Assert.Null(TotpCodes.Match(secret, expected, now, unix / 30));
    }

    [Fact]
    public void AdjacentStepsOnlyAndNoReplay()
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");
        var now = DateTimeOffset.FromUnixTimeSeconds(1200);
        Assert.Equal(39L, TotpCodes.Match(secret, TotpCodes.AtStep(secret, 39), now, -1));
        Assert.Equal(41L, TotpCodes.Match(secret, TotpCodes.AtStep(secret, 41), now, -1));
        Assert.Null(TotpCodes.Match(secret, TotpCodes.AtStep(secret, 38), now, -1));
        Assert.Null(TotpCodes.Match(secret, "12345x", now, -1));
        Assert.Equal("MZXW6YTBOI", TotpCodes.EncodeBase32(Encoding.ASCII.GetBytes("foobar")));
    }

    [Fact]
    public void RecoveryAndThrottleAreOneUseAndRolling()
    {
        var factor = new AdminMfaFactor(Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;
        var codes = factor.Replace("protected fixture", 10, now);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.DoesNotContain(codes[0], factor.RecoveryHashes);
        Assert.True(factor.ConsumeRecovery(codes[0], now));
        Assert.False(factor.ConsumeRecovery(codes[0], now));
        var throttle = new AdminMfaThrottle(Guid.NewGuid());
        for (var i = 0; i < 5; i++)
            throttle.Failed(now.AddSeconds(i));
        Assert.True(throttle.Limited(now.AddMinutes(4)));
        Assert.False(throttle.Limited(now.AddMinutes(5)));
    }
}
