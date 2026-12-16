namespace EStudy.Application.Analytics;

public sealed record RecentStudyActivity(
    Guid Id,
    string? Name,
    string Title,
    string Module,
    string Status,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    decimal? Percent
);
