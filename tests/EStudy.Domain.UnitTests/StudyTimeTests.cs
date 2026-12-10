using EStudy.Domain.Common;
using EStudy.Domain.Engagement;

namespace EStudy.Domain.UnitTests;

public sealed class StudyTimeTests
{
    [Theory]
    [InlineData("America/New_York", 2026, 3, 8, 23)]
    [InlineData("America/New_York", 2026, 11, 1, 25)]
    [InlineData("America/Havana", 2024, 3, 10, 23)]
    [InlineData("America/Havana", 2024, 11, 3, 25)]
    [InlineData("Pacific/Apia", 2011, 12, 29, 24)]
    public void StudyDayUsesActualElapsedTimeAcrossTimeZoneTransitions(string zoneId, int year, int month, int day, int hours)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var at = new DateTimeOffset(year, month, day, zoneId == "Pacific/Apia" ? 20 : 12, 0, 0, TimeSpan.Zero);
        var window = StudyDayWindow.Pin(at, zone, 15);
        Assert.Equal(new DateOnly(year, month, day), window.Date);
        Assert.Equal(TimeSpan.FromHours(hours), window.EndUtc - window.StartUtc);
        Assert.True(window.Contains(at));
        Assert.False(window.Contains(window.EndUtc));
        Assert.Equal(window.EndUtc, StudyDayWindow.Pin(window.EndUtc, zone, 15).StartUtc);
    }

    [Fact]
    public void ActiveTimeUnionsOverlapsCapsIdleSecondsAndSplitsLocalMidnight()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var midnight = new DateTimeOffset(2026, 12, 3, 17, 0, 0, TimeSpan.Zero);
        var previous = StudyDayWindow.Pin(midnight.AddTicks(-1), zone, 15);
        var current = StudyDayWindow.Pin(midnight, zone, 30);
        var capped = ObservedStudyInterval.Between(midnight.AddSeconds(-60), midnight.AddMinutes(5));
        var overlap = ObservedStudyInterval.Between(midnight, midnight.AddSeconds(40));

        Assert.Equal(previous.EndUtc, current.StartUtc);
        Assert.Equal(15, previous.GoalMinutes);
        Assert.Equal(30, current.GoalMinutes);
        var a = new StudyDay(Guid.NewGuid(), Guid.NewGuid(), previous);
        var b = new StudyDay(Guid.NewGuid(), a.LearnerId, current);
        foreach (var interval in new[] { overlap, capped, capped })
        {
            Assert.False(a.Observe(Guid.NewGuid(), interval, midnight.AddMinutes(5)));
            Assert.False(b.Observe(Guid.NewGuid(), interval, midnight.AddMinutes(5)));
        }
        Assert.Equal(TimeSpan.FromSeconds(60).Ticks, a.ActiveTicks);
        Assert.Equal(TimeSpan.FromSeconds(60).Ticks, b.ActiveTicks);
        Assert.Single(b.Intervals);
        Assert.Throws<DomainException>(() => ObservedStudyInterval.Between(midnight, midnight.AddTicks(-1)));
    }

    [Fact]
    public void TimeZoneChangeWestKeepsPinnedStartAndOneWindowPerStudyDate()
    {
        var asia = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var west = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        var at = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        var previous = StudyDayWindow.Pin(at, asia, 15);
        var current = StudyDayWindow.Pin(previous.EndUtc, west, 20, previous);
        Assert.Equal(previous.Date.AddDays(1), current.Date);
        Assert.Equal(previous.EndUtc, current.StartUtc);
        Assert.Equal(20, current.GoalMinutes);
        Assert.True(current.Contains(previous.EndUtc));
        Assert.Equal(current.EndUtc, StudyDayWindow.Pin(current.EndUtc, west, 20, current).StartUtc);
    }

    [Fact]
    public void GoalIsAwardedOnceWhenIntervalsBridgeDisjointSpansAndStreakUsesFacts()
    {
        var start = new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero);
        var day = new StudyDay(Guid.NewGuid(), Guid.NewGuid(), StudyDayWindow.Pin(start, TimeZoneInfo.Utc, 5));
        bool Observe(int begin, int end) => day.Observe(Guid.NewGuid(), ObservedStudyInterval.Between(start.AddSeconds(begin), start.AddSeconds(end)), start.AddSeconds(end));
        Assert.False(Observe(0, 100));
        Assert.False(Observe(200, 300));
        Assert.True(Observe(95, 205));
        Assert.False(Observe(0, 100));
        Assert.Single(day.Intervals);
        Assert.Equal(TimeSpan.FromMinutes(5).Ticks, day.ActiveTicks);
        Assert.Null(day.QualifiedAt);
        var session = Guid.NewGuid();
        day.QualifyFromCompletion(session, start.AddMinutes(6));
        day.QualifyFromDueReview(Guid.NewGuid(), start.AddMinutes(7));
        Assert.Equal(session, day.QualifyingSessionId);
        Assert.Null(day.QualifyingReviewLogId);
    }

    [Fact]
    public void CheckInIsAnIndependentIdempotentFactWithinPinnedDay()
    {
        var at = new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero);
        var day = new StudyDay(Guid.NewGuid(), Guid.NewGuid(), StudyDayWindow.Pin(at, TimeZoneInfo.Utc, 15));
        day.CheckIn(at);
        day.CheckIn(at.AddMinutes(1));
        Assert.Equal(at, day.CheckedInAt);
        Assert.Equal(0L, day.ActiveTicks);
        Assert.Null(day.GoalReachedAt);
        Assert.Null(day.QualifiedAt);
        Assert.Empty(day.Intervals);
        Assert.Throws<DomainException>(() => day.CheckIn(day.EndUtc));
        Assert.Equal(at, day.CheckedInAt);
    }

    [Fact]
    public void StreakCountsEachQualifiedDateOnceAndStopsAtGap()
    {
        var today = new DateOnly(2026, 12, 4);
        DateOnly[] facts = [today, today.AddDays(-3), today.AddDays(-1), today];
        Assert.Equal(2, Streak.CountEndingOn(facts, today));
        Assert.Equal(0, Streak.CountEndingOn(facts, today.AddDays(1)));
    }
}
