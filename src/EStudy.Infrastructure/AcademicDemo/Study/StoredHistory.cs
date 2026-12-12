namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StoredHistory(
    Guid Id,
    string? Payload,
    string? Title,
    string? CourseTitle,
    DateTimeOffset? StartedAt,
    DateTimeOffset CompletedAt,
    decimal? Percent
);
