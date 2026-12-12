namespace EStudy.Application.Learning;

// UC-13 read contract. Only committed UC-08 facts may populate these DTOs.
public sealed record ProgressEnrollmentDto(
    Guid EnrollmentId,
    Guid CourseId,
    Guid CourseVersionId,
    int VersionNumber,
    string CourseTitle,
    int TotalLessons,
    int CompletedLessons,
    int PassedLessons,
    decimal CompletionPercent,
    DateTimeOffset EnrolledAt
);
