// Only this offline process sees the historical clock.
internal sealed class DemoClock : TimeProvider
{
    private readonly DateTimeOffset now =
        DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        );
    public DateTimeOffset Instant { get; private set; }

    public override DateTimeOffset GetUtcNow() => Instant;

    public void At(int day, int minute)
    {
        if (day is < 0 or > 27 || minute is < 0 or >= 1440)
            throw new ArgumentOutOfRangeException();
        var local = now.ToOffset(TimeSpan.FromHours(7));
        var start = new DateTimeOffset(
            local.Date.AddDays(day - 27),
            local.Offset
        );
        Instant = start
            .AddMinutes(
                day == 27
                    ? minute * local.TimeOfDay.TotalMinutes / 1440
                    : minute
            )
            .ToUniversalTime();
        Instant = DateTimeOffset.FromUnixTimeMilliseconds(
            Instant.ToUnixTimeMilliseconds()
        );
    }
}
