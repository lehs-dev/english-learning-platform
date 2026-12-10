using EStudy.Application.Analytics;
using EStudy.Application.Common;

namespace EStudy.Application.UnitTests;

public sealed class AdminAnalyticsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 2, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, 7)]
    [InlineData("7", 7)]
    [InlineData("30", 30)]
    public void PresetsAreRollingUtc(string? preset, int days) =>
        Assert.Equal(new AdminAnalyticsWindow(Now.AddDays(-days), Now), AdminAnalyticsWindow.Parse(preset, null, null, Now));

    [Fact]
    public void ExactNinetyDaysAndExplicitUtc()
    {
        var interval = AdminAnalyticsWindow.Parse(null, "2026-09-01T00:00:00Z", "2026-11-30T00:00:00+00:00", Now);
        Assert.Equal(TimeSpan.FromDays(90), interval.ToUtc - interval.FromUtc);
    }

    [Theory]
    [InlineData("14", null, null)]
    [InlineData("7", "2026-12-01T00:00:00Z", "2026-12-02T00:00:00Z")]
    [InlineData(null, "2026-12-01T00:00:00", "2026-12-02T00:00:00Z")]
    [InlineData(null, "2026-12-01T00:00:00+07:00", "2026-12-02T00:00:00Z")]
    [InlineData(null, "2026-12-02T00:00:00Z", "2026-12-02T00:00:00Z")]
    [InlineData(null, "2026-09-01T00:00:00Z", "2026-12-01T00:00:00Z")]
    [InlineData(null, "2026-12-02T00:00:00Z", null)]
    public void RejectsInvalidWindows(string? preset, string? from, string? to) =>
        Assert.Throws<UseCaseException>(() => AdminAnalyticsWindow.Parse(preset, from, to, Now));
}
