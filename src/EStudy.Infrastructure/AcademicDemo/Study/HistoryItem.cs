namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record HistoryItem(
    Guid Id,
    string Title,
    string? CourseTitle,
    string Module,
    DateTimeOffset CompletedAt,
    long DurationSeconds,
    decimal? Percent,
    string? Mode = null,
    bool IsRetry = false
);
