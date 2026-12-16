namespace EStudy.Application.Analytics;

// P-11 fixed closed UTC cohorts. Counts are internal projection inputs only.
public sealed record AnalyticsSlice
{
    private AnalyticsSlice(
        Guid courseVersionId,
        DateTimeOffset start,
        DateTimeOffset end
    )
    {
        CourseVersionId = courseVersionId;
        PeriodStartUtc = start;
        PeriodEndUtc = end;
    }

    public Guid CourseVersionId { get; }
    public DateTimeOffset PeriodStartUtc { get; }
    public DateTimeOffset PeriodEndUtc { get; }

    public static AnalyticsSlice? TryCreate(
        Guid versionId,
        int year,
        int month,
        DateTimeOffset now
    )
    {
        if (
            versionId == Guid.Empty
            || year is < 1 or > 9998
            || month is < 1 or > 12
        )
            return null;
        var start = new DateTimeOffset(year, month, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(1);
        var utc = now.ToUniversalTime();
        var currentMonth = new DateTimeOffset(
            utc.Year,
            utc.Month,
            1,
            0,
            0,
            0,
            TimeSpan.Zero
        );
        if (end > currentMonth || (currentMonth - start).TotalDays > 366)
            return null;
        return new AnalyticsSlice(versionId, start, end);
    }
}
