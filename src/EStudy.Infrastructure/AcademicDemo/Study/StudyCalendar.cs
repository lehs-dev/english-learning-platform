namespace EStudy.Infrastructure.AcademicDemo;

internal static class StudyCalendar
{
    internal static readonly TimeSpan DemoOffset = TimeSpan.FromHours(7);

    internal static DateOnly Day(DateTimeOffset value) =>
        DateOnly.FromDateTime(value.ToOffset(DemoOffset).DateTime);

    internal static long DurationSeconds(
        DateTimeOffset start,
        DateTimeOffset end,
        long pausedMilliseconds = 0
    ) =>
        Math.Max(
            0,
            (long)((end - start).TotalMilliseconds - pausedMilliseconds) / 1000
        );

    internal static int Streak(DateOnly today, IEnumerable<DateOnly> days)
    {
        var activeDays = days.ToHashSet();
        var anchor = activeDays.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (activeDays.Contains(anchor.AddDays(-streak)))
            streak++;
        return streak;
    }
}
