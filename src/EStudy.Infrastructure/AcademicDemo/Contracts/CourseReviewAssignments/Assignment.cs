namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Assignment(
    Guid CourseRevision,
    Guid ReviewRequestId,
    Guid? AssignmentRevision,
    Guid ReviewerId,
    string? Reason
);
