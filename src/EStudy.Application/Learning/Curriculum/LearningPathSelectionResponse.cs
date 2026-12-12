namespace EStudy.Application.Learning;

public sealed record LearningPathSelectionResponse(
    Guid Id,
    Guid CurriculumVersionId,
    DateTimeOffset SelectedAt
);
