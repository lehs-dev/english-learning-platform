namespace EStudy.Application.Learning.Knowledge;

public sealed record PracticeOption(
    long UnitId,
    long LessonId,
    long VersionId,
    string Title,
    string Mode,
    string Kind,
    int Minutes,
    int Level,
    long? PrerequisiteId,
    DateOnly? LastPracticed
);
