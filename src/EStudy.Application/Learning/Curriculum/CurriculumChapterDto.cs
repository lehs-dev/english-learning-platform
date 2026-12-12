namespace EStudy.Application.Learning;

public sealed record CurriculumChapterDto(
    Guid Id,
    string Title,
    int Position,
    IReadOnlyList<CurriculumItemDto> Items
);
