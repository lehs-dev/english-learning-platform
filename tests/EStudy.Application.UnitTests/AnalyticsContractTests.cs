using System.Text.Json;
using EStudy.Application.Analytics;

namespace EStudy.Application.UnitTests;

public sealed class AnalyticsContractTests
{
    private static readonly Guid Version = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);
    private static AnalyticsSlice Slice => AnalyticsSlice.TryCreate(Version, 2026, 11, Now)!;

    [Fact]
    public void AtThresholdUsesSeparateDenominatorsAndRoundsOnlyDisplay()
    {
        // Same expected counts as independent SQL oracle v1: 7 sessions,
        // 5 completed, 6 graded outcomes, 2 incorrect, 5 contributors.
        var dto = AnalyticsContract.Project(Slice, new(7, 5, 5, 6, 2, 5));
        var metrics = Assert.IsType<AnalyticsMetricsDto>(dto.Metrics);
        Assert.Equal(new AnalyticsMetricDto(5, 7, 71.43m), metrics.Completion);
        Assert.Equal(new AnalyticsMetricDto(2, 6, 33.33m), metrics.Error);
        Assert.Equal(Version, dto.CourseVersionId);
    }

    [Fact]
    public void FourLearnersEvenWithManySessionsCannotRelease()
    {
        Assert.Null(AnalyticsContract.Project(Slice, new(20, 16, 4, 30, 20, 4)).Metrics);
        Assert.Null(AnalyticsContract.Project(Slice, new(20, 16, 8, 30, 20, 4)).Metrics);
    }

    [Fact]
    public void EmptyUnsealedAndSuppressedAreIndistinguishable()
    {
        var empty = AnalyticsContract.Project(Slice, new(0, 0, 0, 0, 0, 0));
        Assert.Equal(empty, AnalyticsContract.Project(Slice, null));
        Assert.Equal(empty, AnalyticsContract.Project(Slice, new(4, 4, 4, 4, 1, 4)));
    }

    [Theory]
    [InlineData(2026, 12)]
    [InlineData(2027, 1)]
    [InlineData(2025, 11)]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    public void RejectsOpenFutureOldAndInvalidMonths(int year, int month) =>
        Assert.Null(AnalyticsSlice.TryCreate(Version, year, month, Now));

    [Fact]
    public void FixedUtcMonthsAreDisjointAndPinnedToVersion()
    {
        var october = AnalyticsSlice.TryCreate(Version, 2026, 10, Now)!;
        Assert.Equal(october.PeriodEndUtc, Slice.PeriodStartUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), Slice.PeriodEndUtc);
        Assert.Null(AnalyticsSlice.TryCreate(Guid.Empty, 2026, 11, Now));
        var other = AnalyticsSlice.TryCreate(Guid.NewGuid(), 2026, 11, Now)!;
        Assert.NotEqual(Slice.CourseVersionId, other.CourseVersionId);
    }

    [Fact]
    public void ImpossibleAggregateFailsRatherThanPublishing()
    {
        Assert.Throws<ArgumentException>(() => AnalyticsContract.Project(Slice, new(5, 6, 5, 5, 1, 5)));
        Assert.Throws<ArgumentException>(() => AnalyticsContract.Project(Slice, new(5, 5, 5, 5, 6, 5)));
    }

    [Fact]
    public void SerializedDtoOnlyContainsAllowListedAggregateFields()
    {
        var dto = AnalyticsContract.Project(Slice, new(7, 5, 5, 6, 2, 5));
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(new[] { "courseVersionId", "metrics", "periodEndUtc", "periodStartUtc" },
            document.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray());
        var metrics = document.RootElement.GetProperty("metrics");
        Assert.Equal(new[] { "completion", "error" },
            metrics.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray());
        foreach (var metric in metrics.EnumerateObject())
            Assert.Equal(new[] { "denominator", "numerator", "ratePercent" },
                metric.Value.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray());
    }
}
