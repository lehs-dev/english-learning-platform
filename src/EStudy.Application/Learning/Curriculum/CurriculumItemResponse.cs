namespace EStudy.Application.Learning;

public sealed record CurriculumItemResponse(
    Guid Id,
    string Title,
    int Position,
    string Kind,
    bool IsAvailable,
    bool IsCompleted,
    bool HasPassed
);
