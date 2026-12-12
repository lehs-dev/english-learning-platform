using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// Shared ranking calendar, independent of a learner's study timezone and the XP ledger.
public sealed record LeaderboardPeriod
{
    public const string TimeZoneId = "Asia/Ho_Chi_Minh";

    public LeaderboardPeriodKind Kind { get; }
    public DateTimeOffset? StartUtc { get; }
    public DateTimeOffset? EndUtcExclusive { get; }

    private LeaderboardPeriod(
        LeaderboardPeriodKind kind,
        DateTimeOffset? startUtc,
        DateTimeOffset? endUtcExclusive
    )
    {
        Kind = kind;
        StartUtc = startUtc;
        EndUtcExclusive = endUtcExclusive;
    }

    public static LeaderboardPeriod At(
        LeaderboardPeriodKind kind,
        DateTimeOffset instant
    )
    {
        if (kind == LeaderboardPeriodKind.AllTime)
            return new(kind, null, null);
        if (!Enum.IsDefined(kind))
            throw new DomainException(
                "leaderboard.invalid_period",
                "Choose daily, weekly, monthly or all-time."
            );

        var zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        var date = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(instant, zone).DateTime
        );
        var start = kind switch
        {
            LeaderboardPeriodKind.Weekly => date.AddDays(
                -((int)date.DayOfWeek + 6) % 7
            ),
            LeaderboardPeriodKind.Monthly => new DateOnly(
                date.Year,
                date.Month,
                1
            ),
            _ => date,
        };
        var end = kind switch
        {
            LeaderboardPeriodKind.Weekly => start.AddDays(7),
            LeaderboardPeriodKind.Monthly => start.AddMonths(1),
            _ => start.AddDays(1),
        };
        return new(kind, MidnightUtc(start, zone), MidnightUtc(end, zone));
    }

    public bool Contains(DateTimeOffset instant) =>
        (!StartUtc.HasValue || instant >= StartUtc.Value)
        && (!EndUtcExclusive.HasValue || instant < EndUtcExclusive.Value);

    private static DateTimeOffset MidnightUtc(
        DateOnly date,
        TimeZoneInfo zone
    ) =>
        new(
            TimeZoneInfo.ConvertTimeToUtc(
                date.ToDateTime(TimeOnly.MinValue),
                zone
            ),
            TimeSpan.Zero
        );
}
