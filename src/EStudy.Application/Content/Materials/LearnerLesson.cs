namespace EStudy.Application.Content.Materials;

public sealed record LearnerLesson(
    string Id,
    string Module,
    string? Title,
    string? Level,
    string? Topic,
    string? Body,
    string? Symbol,
    string[]? Examples,
    string[]? Notes,
    string[] Modes,
    Dictionary<string, LessonPractice>? Practice,
    int ItemCount,
    bool IsArchived,
    LessonTranslation[]? Pairs,
    LessonVideo? Video
);
