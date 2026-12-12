namespace EStudy.Application.Learning;

public sealed record ProgressLessonDto(
    Guid LessonId,
    string LessonTitle,
    int SectionPosition,
    int LessonPosition,
    bool IsCompleted,
    bool HasPassed,
    decimal? BestScore,
    Guid? LastSessionId,
    DateTimeOffset? FirstCompletedAt,
    Guid? OpenSessionId = null
);
