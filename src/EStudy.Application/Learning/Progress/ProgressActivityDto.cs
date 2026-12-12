namespace EStudy.Application.Learning;

public sealed record ProgressActivityDto(
    Guid SessionId,
    Guid CourseVersionId,
    Guid LessonId,
    string LessonTitle,
    string Mode,
    decimal EarnedPoints,
    decimal MaxPoints,
    decimal? ScorePercent,
    bool? Passed,
    decimal EffectivePassThreshold,
    DateTimeOffset CompletedAt
);
