internal sealed record StartSessionInput(
    Guid EnrollmentId,
    Guid LessonId,
    string Mode,
    string RequestKey,
    bool ForceNew
);
