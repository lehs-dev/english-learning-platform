namespace EStudy.Application.Learning;

public sealed record CurriculumPage(
    Guid AccountId,
    IReadOnlyList<CurriculumSummaryDto> Items,
    bool HasMore,
    PathSelectionDto? Selection
);
