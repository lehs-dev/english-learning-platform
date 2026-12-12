using System.Globalization;
using System.Text.RegularExpressions;
using EStudy.Application.Common;

namespace EStudy.Application.Analytics;

public sealed record AdminAnalyticsWindow(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc
)
{
    public static AdminAnalyticsWindow Parse(
        string? preset,
        string? from,
        string? to,
        DateTimeOffset now
    )
    {
        now = now.ToUniversalTime();
        if (from is null && to is null && (preset is null or "7" or "30"))
            return new(now.AddDays(preset == "30" ? -30 : -7), now);
        if (
            preset is not null
            || !TryUtc(from, out var start)
            || !TryUtc(to, out var end)
            || start >= end
            || end - start > TimeSpan.FromDays(90)
        )
            throw new UseCaseException(
                400,
                "analytics.invalid_window",
                "Choose 7 or 30 days, or a UTC interval of at most 90 days."
            );
        return new(start, end);
    }

    private static bool TryUtc(string? value, out DateTimeOffset instant)
    {
        instant = default;
        return value is not null
            && value.Length <= 40
            && Regex.IsMatch(
                value,
                @"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|\+00:00)\z"
            )
            && DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out instant
            )
            && instant.Offset == TimeSpan.Zero;
    }
}
