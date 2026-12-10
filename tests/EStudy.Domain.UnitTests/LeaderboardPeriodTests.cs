using System.Globalization;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement;

namespace EStudy.Domain.UnitTests;

public sealed class LeaderboardPeriodTests
{
    [Theory]
    [InlineData(LeaderboardPeriodKind.Daily, "2026-12-02T16:59:59.9999999Z", "2026-12-01T17:00:00Z", "2026-12-02T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Daily, "2026-12-02T17:00:00Z", "2026-12-02T17:00:00Z", "2026-12-03T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Weekly, "2026-11-29T16:59:59.9999999Z", "2026-11-22T17:00:00Z", "2026-11-29T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Weekly, "2026-11-29T17:00:00Z", "2026-11-29T17:00:00Z", "2026-12-06T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Monthly, "2026-11-30T16:59:59.9999999Z", "2026-10-31T17:00:00Z", "2026-11-30T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Monthly, "2026-11-30T17:00:00Z", "2026-11-30T17:00:00Z", "2026-12-31T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Monthly, "2026-12-31T17:00:00Z", "2026-12-31T17:00:00Z", "2027-01-31T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Weekly, "2027-01-01T00:00:00Z", "2026-12-27T17:00:00Z", "2027-01-03T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Monthly, "2028-02-29T10:00:00Z", "2028-01-31T17:00:00Z", "2028-02-29T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Monthly, "2027-02-28T10:00:00Z", "2027-01-31T17:00:00Z", "2027-02-28T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Daily, "2026-12-03T00:00:00+07:00", "2026-12-02T17:00:00Z", "2026-12-03T17:00:00Z")]
    [InlineData(LeaderboardPeriodKind.Daily, "2026-12-02T09:00:00-08:00", "2026-12-02T17:00:00Z", "2026-12-03T17:00:00Z")]
    public void Calendar_uses_shared_zone_and_half_open_utc_bounds(LeaderboardPeriodKind kind, string instant,
        string expectedStart, string expectedEnd)
    {
        var now = Parse(instant);
        var start = Parse(expectedStart);
        var end = Parse(expectedEnd);
        var period = LeaderboardPeriod.At(kind, now);

        Assert.Equal(kind, period.Kind);
        Assert.Equal(start, period.StartUtc);
        Assert.Equal(end, period.EndUtcExclusive);
        Assert.Equal(TimeSpan.Zero, period.StartUtc!.Value.Offset);
        Assert.Equal(TimeSpan.Zero, period.EndUtcExclusive!.Value.Offset);
        Assert.True(period.Contains(now));
        Assert.False(period.Contains(start.AddTicks(-1)));
        Assert.True(period.Contains(start));
        Assert.True(period.Contains(end.AddTicks(-1)));
        Assert.False(period.Contains(end));
        Assert.Equal(period, LeaderboardPeriod.At(kind, start));
        Assert.NotEqual(period, LeaderboardPeriod.At(kind, end));
    }

    [Fact]
    public void All_time_has_no_calendar_bounds()
    {
        var period = LeaderboardPeriod.At(LeaderboardPeriodKind.AllTime, DateTimeOffset.UnixEpoch);

        Assert.Equal(LeaderboardPeriodKind.AllTime, period.Kind);
        Assert.Null(period.StartUtc);
        Assert.Null(period.EndUtcExclusive);
        Assert.True(period.Contains(DateTimeOffset.MinValue));
        Assert.True(period.Contains(DateTimeOffset.MaxValue));
        Assert.Equal(period, LeaderboardPeriod.At(LeaderboardPeriodKind.AllTime, Parse("2026-12-03T00:00:00Z")));
    }

    [Fact]
    public void Unknown_period_kind_is_rejected()
    {
        Assert.Throws<DomainException>(() => LeaderboardPeriod.At((LeaderboardPeriodKind)999, DateTimeOffset.UnixEpoch));
    }

    private static DateTimeOffset Parse(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}
