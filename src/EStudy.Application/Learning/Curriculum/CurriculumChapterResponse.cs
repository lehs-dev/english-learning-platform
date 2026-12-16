namespace EStudy.Application.Learning;

public sealed record CurriculumChapterResponse(
    Guid Id,
    string Title,
    int Position,
    IReadOnlyList<CurriculumItemResponse> Items
);
