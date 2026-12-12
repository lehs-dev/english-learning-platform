namespace EStudy.Application.Learning;

public sealed record CurriculumDetailData(
    CurriculumSummaryDto Version,
    IReadOnlyList<CurriculumChapterDto> Chapters,
    bool CanSelect = false
);
