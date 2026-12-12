namespace EStudy.Application.Learning;

public sealed record CurriculumDetailResponse(
    Guid AccountId,
    CurriculumSummaryResponse Version,
    IReadOnlyList<CurriculumChapterResponse> Chapters,
    Guid? NextItemId,
    LearningPathSelectionResponse? Selection,
    Guid? SelectedChapterId,
    bool CanSelect
);
