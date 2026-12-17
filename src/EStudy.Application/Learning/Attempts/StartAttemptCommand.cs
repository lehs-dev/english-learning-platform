namespace EStudy.Application.Learning.Attempts;

public sealed record StartAttemptCommand(
    long LessonId,
    Guid RequestId,
    string Mode = "Standard",
    string Intent = "Study",
    byte? Difficulty = null,
    long? RetryOfId = null,
    bool Restart = false,
    byte[]? ExpectedStamp = null,
    long? StudyTaskId = null
);
