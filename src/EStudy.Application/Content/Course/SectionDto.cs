namespace EStudy.Application.Content;

public sealed record SectionDto(
    Guid Id,
    string Title,
    string? Objective,
    int Position,
    bool IsDefault,
    IReadOnlyList<LessonDto> Lessons
);
