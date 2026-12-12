namespace EStudy.Domain.Engagement;

public static class Streak
{
    // Projection only: qualification policy and today's grace window are
    // not decided here. The caller supplies the explicitly qualified dates
    // and the end date of the requested consecutive run.
    public static int CountEndingOn(
        IEnumerable<DateOnly> qualifiedDates,
        DateOnly endDate
    )
    {
        var dates = qualifiedDates.ToHashSet();
        var count = 0;
        var date = endDate;
        while (dates.Contains(date))
        {
            count++;
            if (date == DateOnly.MinValue)
                break;
            date = date.AddDays(-1);
        }
        return count;
    }
}
