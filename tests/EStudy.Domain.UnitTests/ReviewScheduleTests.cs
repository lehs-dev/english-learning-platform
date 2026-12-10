using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class ReviewScheduleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 7, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, RecallRating.Again, 0, 10)]
    [InlineData(0, RecallRating.Hard, 0, 1440)]
    [InlineData(0, RecallRating.Good, 1, 4320)]
    [InlineData(0, RecallRating.Easy, 2, 10080)]
    [InlineData(6, RecallRating.Again, 0, 10)]
    [InlineData(6, RecallRating.Hard, 5, 86400)]
    [InlineData(6, RecallRating.Good, 6, 129600)]
    [InlineData(6, RecallRating.Easy, 6, 129600)]
    [InlineData(2, RecallRating.Good, 3, 20160)]
    [InlineData(3, RecallRating.Good, 4, 43200)]
    public void Rating_reschedules_from_review_time_with_bounded_stage(int stage, RecallRating rating, int next, int minutes)
    {
        var previous = new ReviewSchedule(stage, Now.AddDays(-2));
        var result = previous.Review(rating, Now);
        Assert.Equal(previous, result.Previous);
        Assert.Equal(Now.AddDays(-2), previous.DueAt);
        Assert.Equal(next, result.Next.Stage);
        Assert.Equal(Now.AddMinutes(minutes), result.Next.DueAt);
        Assert.Equal(rating, result.Rating);
        Assert.Equal(Now, result.ReviewedAt);
        Assert.Equal("P-05/v1", result.PolicyVersion);
        Assert.True(result.WasDue);
        Assert.Equal(rating != RecallRating.Again, result.DueXpEligible);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Due_boundary_is_inclusive(long ticks, bool expected)
    {
        var schedule = new ReviewSchedule(2, Now.AddTicks(ticks));
        Assert.Equal(expected, schedule.IsDue(Now));
        Assert.Equal(expected, schedule.Review(RecallRating.Good, Now).WasDue);
    }

    [Theory]
    [InlineData(RecallRating.Again, 0, 10)]
    [InlineData(RecallRating.Hard, 1, 4320)]
    [InlineData(RecallRating.Good, 3, 20160)]
    [InlineData(RecallRating.Easy, 4, 43200)]
    public void Early_review_reschedules_without_due_xp(RecallRating rating, int next, int minutes)
    {
        var result = new ReviewSchedule(2, Now.AddDays(90)).Review(rating, Now);
        Assert.False(result.WasDue);
        Assert.False(result.DueXpEligible);
        Assert.Equal(next, result.Next.Stage);
        Assert.Equal(Now.AddMinutes(minutes), result.Next.DueAt);
    }

    [Fact]
    public void New_entry_is_due_immediately_and_times_are_utc()
    {
        var local = Now.ToOffset(TimeSpan.FromHours(7));
        var initial = ReviewSchedule.NewlyAdded(local);
        Assert.Equal(0, initial.Stage);
        Assert.Equal(Now, initial.DueAt);
        Assert.Equal(TimeSpan.Zero, initial.DueAt.Offset);
        var result = initial.Review(RecallRating.Good, local);
        Assert.True(result.WasDue);
        Assert.Equal(TimeSpan.Zero, result.ReviewedAt.Offset);
        Assert.Equal(TimeSpan.Zero, result.Next.DueAt.Offset);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void Invalid_stage_is_rejected(int stage) =>
        Assert.Equal("review.invalid_stage", Assert.Throws<DomainException>(() => new ReviewSchedule(stage, Now)).Code);

    [Fact]
    public void Invalid_rating_does_not_mutate_schedule()
    {
        var schedule = new ReviewSchedule(4, Now);
        Assert.Equal("review.invalid_rating", Assert.Throws<DomainException>(() => schedule.Review((RecallRating)99, Now)).Code);
        Assert.Equal(4, schedule.Stage);
        Assert.Equal(Now, schedule.DueAt);
    }
}
