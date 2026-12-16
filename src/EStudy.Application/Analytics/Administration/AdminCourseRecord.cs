namespace EStudy.Application.Analytics.Administration;

public sealed record AdminCourseRecord(
    Guid Id,
    Guid CourseId,
    Guid AuthorId,
    int Number,
    string Title,
    string? Author,
    string Level,
    DateTimeOffset? RecordedAt,
    string DateKind,
    string Status
);
