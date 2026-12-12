namespace EStudy.Infrastructure.SelfStudy.History;

internal sealed record StoredStudyHistory(
    Guid Id,
    string? Payload,
    string? Title,
    string? CourseTitle,
    DateTimeOffset? StartedAt,
    DateTimeOffset CompletedAt,
    decimal? Percent
);
