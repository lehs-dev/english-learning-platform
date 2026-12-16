namespace EStudy.Application.Learning;

public sealed record CurriculumDetailProjection(
    CurriculumSummaryResponse Version,
    IReadOnlyList<CurriculumChapterResponse> Chapters,
    bool CanSelect = false
);
