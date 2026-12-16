namespace EStudy.Application.Analytics;

public sealed record StudyActivity(
    Guid Id,
    Guid LearnerId,
    string Title,
    string Module,
    string Status,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    decimal? Percent
);
