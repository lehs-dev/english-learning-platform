namespace EStudy.Application.Learning;

public sealed record VideoSessionPin(
    Guid Id,
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    string Status
);
