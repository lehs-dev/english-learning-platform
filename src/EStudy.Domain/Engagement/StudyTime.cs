using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// Persist the window along with its date, timezone and goal; never resolve
// an existing row again using the learner's current Settings.
public sealed record StudyDayWindow
{
    internal StudyDayWindow(DateOnly date, string timeZoneId, int goalMinutes,
        DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        Date = date;
        TimeZoneId = timeZoneId;
        GoalMinutes = goalMinutes;
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateOnly Date { get; }
    public string TimeZoneId { get; }
    public int GoalMinutes { get; }
    public DateTimeOffset StartUtc { get; }
    public DateTimeOffset EndUtc { get; }

    // Zone must come from the validated IANA profile catalogue.
    public static StudyDayWindow Pin(DateTimeOffset observedAt, TimeZoneInfo zone, int goalMinutes,
        StudyDayWindow? previous = null)
    {
        if (goalMinutes is < 5 or > 180)
            throw new DomainException("engagement.invalid_goal", "Goal must be 5–180 minutes.");
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(observedAt, zone).DateTime);
        if (previous is not null && date <= previous.Date)
            date = previous.Date.AddDays(1);
        var start = StartOfDay(date, zone);
        if (previous is not null && (start < previous.EndUtc || start > observedAt))
            start = previous.EndUtc;
        return new(date, zone.Id, goalMinutes, start, StartOfDay(date.AddDays(1), zone));
    }

    public bool Contains(DateTimeOffset instant) => instant >= StartUtc && instant < EndUtc;

    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        if (MapLocal(midnight, zone) is { } exact)
            return exact;

        // Locate the end of a gap that includes midnight, then refine to the
        // first valid tick. End boundaries also cover full skipped civil dates.
        var low = midnight.Ticks;
        for (var hour = 1; hour <= 48; hour++)
        {
            var candidate = midnight.AddHours(hour);
            if (MapLocal(candidate, zone) is null)
            {
                low = candidate.Ticks;
                continue;
            }
            var high = candidate.Ticks;
            while (high - low > 1)
            {
                var middle = low + (high - low) / 2;
                if (MapLocal(new DateTime(middle), zone) is null)
                    low = middle;
                else
                    high = middle;
            }
            return MapLocal(new DateTime(high), zone)!.Value;
        }
        throw new DomainException("engagement.unsupported_boundary", "The local day has no supported boundary.");
    }

    private static DateTimeOffset? MapLocal(DateTime local, TimeZoneInfo zone)
    {
        // Probe actual UTC offsets around the boundary. On Linux the local
        // ambiguity flag can miss a transition at midnight (e.g. Havana).
        var probe = new DateTimeOffset(local, TimeSpan.Zero);
        var offsets = new[] { zone.GetUtcOffset(probe.AddDays(-1)), zone.GetUtcOffset(probe),
            zone.GetUtcOffset(probe.AddDays(1)) };
        DateTimeOffset? earliest = null;
        foreach (var offset in offsets.Distinct())
        {
            var candidate = new DateTimeOffset(local, offset).ToUniversalTime();
            if (TimeZoneInfo.ConvertTime(candidate, zone).DateTime == local &&
                (earliest is null || candidate < earliest))
                earliest = candidate;
        }
        return earliest;
    }
}

// Server-observed, half-open interval. Never construct from client duration.
// The caller must first validate session ownership and active state.
public sealed record ObservedStudyInterval
{
    private ObservedStudyInterval(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateTimeOffset StartUtc { get; }
    public DateTimeOffset EndUtc { get; }

    public static ObservedStudyInterval Between(DateTimeOffset previousObservation, DateTimeOffset observation)
    {
        var start = previousObservation.ToUniversalTime();
        var end = observation.ToUniversalTime();
        if (end < start)
            throw new DomainException("engagement.clock_regression", "Observation cannot precede its start.");
        if (end - start > TimeSpan.FromSeconds(120))
            end = start.AddSeconds(120);
        return new(start, end);
    }
}

public static class Streak
{
    // Projection only: qualification policy and today's grace window are
    // not decided here. The caller supplies the explicitly qualified dates
    // and the end date of the requested consecutive run.
    public static int CountEndingOn(IEnumerable<DateOnly> qualifiedDates, DateOnly endDate)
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
