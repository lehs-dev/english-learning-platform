using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed class IanaTimeZoneCatalogue : ITimeZoneCatalogue
{
    public IReadOnlyList<string> Ids { get; } =
        Array.AsReadOnly(
            TimeZoneInfo
                .GetSystemTimeZones()
                .Select(zone =>
                    TimeZoneInfo.TryConvertWindowsIdToIanaId(
                        zone.Id,
                        out var iana
                    )
                        ? iana
                        : zone.Id
                )
                .OfType<string>()
                .Append("UTC")
                .Append("Asia/Ho_Chi_Minh")
                .Where(IsSupported)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray()
        );

    public bool IsValid(string? id) => IsSupported(id);

    private static bool IsSupported(string? id) =>
        id is { Length: > 0 and <= 128 }
        && id == id.Trim()
        && (
            id == "UTC"
            || (
                id.Contains('/')
                && TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out _)
            )
        )
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out _);
}
