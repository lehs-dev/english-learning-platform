namespace EStudy.Application.Identity;

public sealed record ProfileOptions(
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Accents,
    IReadOnlyList<string> TimeZones,
    bool PlacementTestAvailable
);
