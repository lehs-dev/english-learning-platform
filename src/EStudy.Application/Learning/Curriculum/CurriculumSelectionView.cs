namespace EStudy.Application.Learning;

public sealed record CurriculumSelectionView(
    Guid AccountId,
    PathSelectionDto Selection
);
