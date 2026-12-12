internal sealed record StartCourseSessionRequest(
    Guid EnrollmentId,
    Guid LessonId,
    string Mode,
    string RequestKey,
    bool ForceNew
);
