using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// Persist the window along with its date, timezone and goal; never resolve
// an existing row again using the learner's current Settings.
public sealed record StudyDayWindow
{
    internal StudyDayWindow(
        DateOnly date,
        string timeZoneId,
        int goalMinutes,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc
    )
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
    public static StudyDayWindow Pin(
        DateTimeOffset observedAt,
        TimeZoneInfo zone,
        int goalMinutes,
        StudyDayWindow? previous = null
    )
    {
        if (goalMinutes is < 5 or > 180)
            throw new DomainException(
                "engagement.invalid_goal",
                "Goal must be 5–180 minutes."
            );
        var (date, start, end) = Bounds(
            observedAt,
            zone,
            previous?.Date,
            previous?.EndUtc
        );
        return new(date, zone.Id, goalMinutes, start, end);
    }

    internal static (
        DateOnly Date,
        DateTimeOffset StartUtc,
        DateTimeOffset EndUtc
    ) Bounds(
        DateTimeOffset observedAt,
        TimeZoneInfo zone,
        DateOnly? previousDate,
        DateTimeOffset? previousEnd
    )
    {
        var date = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(observedAt, zone).DateTime
        );
        if (previousDate.HasValue && date <= previousDate.Value)
            date = previousDate.Value.AddDays(1);
        var start = StartOfDay(date, zone);
        if (
            previousEnd.HasValue
            && (start < previousEnd.Value || start > observedAt)
        )
            start = previousEnd.Value;
        return (date, start, StartOfDay(date.AddDays(1), zone));
    }

    public bool Contains(DateTimeOffset instant) =>
        instant >= StartUtc && instant < EndUtc;

    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var midnight = date.ToDateTime(
            TimeOnly.MinValue,
            DateTimeKind.Unspecified
        );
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
        throw new DomainException(
            "engagement.unsupported_boundary",
            "The local day has no supported boundary."
        );
    }

    private static DateTimeOffset? MapLocal(DateTime local, TimeZoneInfo zone)
    {
        // Probe actual UTC offsets around the boundary. On Linux the local
        // ambiguity flag can miss a transition at midnight (e.g. Havana).
        var probe = new DateTimeOffset(local, TimeSpan.Zero);
        var offsets = new[]
        {
            zone.GetUtcOffset(probe.AddDays(-1)),
            zone.GetUtcOffset(probe),
            zone.GetUtcOffset(probe.AddDays(1)),
        };
        DateTimeOffset? earliest = null;
        foreach (var offset in offsets.Distinct())
        {
            var candidate = new DateTimeOffset(local, offset).ToUniversalTime();
            if (
                TimeZoneInfo.ConvertTime(candidate, zone).DateTime == local
                && (earliest is null || candidate < earliest)
            )
                earliest = candidate;
        }
        return earliest;
    }
}
