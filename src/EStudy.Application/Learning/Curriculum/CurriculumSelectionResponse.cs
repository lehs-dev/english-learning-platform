namespace EStudy.Application.Learning;

public sealed record CurriculumSelectionResponse(
    Guid AccountId,
    LearningPathSelectionResponse Selection
);
