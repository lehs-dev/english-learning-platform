namespace EStudy.Application.Learning.Knowledge;

public sealed record CheckPaper(
    long LessonId,
    long VersionId,
    string Title,
    string Mode,
    int Minutes
);
