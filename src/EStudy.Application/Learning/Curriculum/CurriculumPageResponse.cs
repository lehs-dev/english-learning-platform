namespace EStudy.Application.Learning;

public sealed record CurriculumPageResponse(
    Guid AccountId,
    IReadOnlyList<CurriculumSummaryResponse> Items,
    bool HasMore,
    LearningPathSelectionResponse? Selection
);
