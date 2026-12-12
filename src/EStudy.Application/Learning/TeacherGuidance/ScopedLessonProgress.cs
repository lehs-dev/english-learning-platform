namespace EStudy.Application.Learning;

public sealed record ScopedLessonProgress(
    Guid LessonId,
    string Title,
    bool Completed,
    bool? Passed,
    decimal? BestScorePercent,
    DateTimeOffset? LastStudiedAt,
    long ActiveSeconds
);
