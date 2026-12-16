namespace EStudy.Application.Analytics.Administration;

public sealed record AdminEnrollmentRecord(
    Guid Id,
    Guid LearnerId,
    Guid CourseVersionId,
    Guid CourseId,
    Guid AuthorId,
    string? Name,
    string? Teacher,
    string Course,
    DateTimeOffset EnrolledAt,
    string Status,
    string Source
);
