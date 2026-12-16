namespace EStudy.Application.SelfStudy;

public sealed record StudyHistoryItem(
    Guid Id,
    string Title,
    string? CourseTitle,
    string Module,
    DateTimeOffset CompletedAt,
    long DurationSeconds,
    decimal? Percent,
    string? Mode = null,
    bool IsRetry = false
) : IStudyHistoryEntry;
