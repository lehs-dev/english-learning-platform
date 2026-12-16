namespace EStudy.Application.SelfStudy;

public sealed record CoursePlanLesson(
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    string Title,
    Guid? OpenSessionId,
    int Required,
    int Remaining
);
