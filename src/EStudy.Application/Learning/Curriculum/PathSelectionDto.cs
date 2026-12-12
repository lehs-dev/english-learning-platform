namespace EStudy.Application.Learning;

public sealed record PathSelectionDto(
    Guid Id,
    Guid CurriculumVersionId,
    DateTimeOffset SelectedAt
);
