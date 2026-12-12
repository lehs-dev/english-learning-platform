namespace EStudy.Application.Learning;

public sealed record EnrollmentDto(
    Guid Id,
    Guid CourseVersionId,
    Guid CourseId,
    string Title,
    string Level,
    string Status,
    DateTimeOffset EnrolledAt,
    bool? IsCompleted = null
);
