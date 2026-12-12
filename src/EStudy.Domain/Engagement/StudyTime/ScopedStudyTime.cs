namespace EStudy.Domain.Engagement;

public static class ScopedStudyTime
{
    // Union only intervals already filtered to the permitted scope.
    public static long Seconds(
        IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> intervals
    )
    {
        long ticks = 0;
        DateTimeOffset? start = null,
            end = null;
        foreach (
            var interval in intervals.OrderBy(x => x.Start).ThenBy(x => x.End)
        )
        {
            if (interval.Start >= interval.End)
                continue;
            if (end is null || interval.Start > end.Value)
            {
                if (end is not null)
                    ticks += (end.Value - start!.Value).Ticks;
                start = interval.Start;
                end = interval.End;
            }
            else if (interval.End > end.Value)
                end = interval.End;
        }
        if (end is not null)
            ticks += (end.Value - start!.Value).Ticks;
        return ticks / TimeSpan.TicksPerSecond;
    }
}
