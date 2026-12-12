namespace EStudy.Application.Learning;

public sealed record CurriculumItemDto(
    Guid Id,
    string Title,
    int Position,
    string Kind,
    bool IsAvailable,
    bool IsCompleted,
    bool HasPassed
);
