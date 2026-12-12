namespace EStudy.Application.Learning;

public sealed record CurriculumDetail(
    Guid AccountId,
    CurriculumSummaryDto Version,
    IReadOnlyList<CurriculumChapterDto> Chapters,
    Guid? NextItemId,
    PathSelectionDto? Selection,
    Guid? SelectedChapterId,
    bool CanSelect
);
