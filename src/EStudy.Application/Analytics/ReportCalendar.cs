namespace EStudy.Application.Analytics;

public static class ReportCalendar
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateOnly LocalDay(DateTimeOffset value) =>
        DateOnly.FromDateTime(value.ToOffset(Offset).DateTime);

    public static DateTimeOffset Midnight(DateOnly date) =>
        new DateTimeOffset(
            date.ToDateTime(TimeOnly.MinValue),
            Offset
        ).ToUniversalTime();
}
