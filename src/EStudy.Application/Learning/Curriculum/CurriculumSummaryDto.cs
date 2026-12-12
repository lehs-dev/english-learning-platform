namespace EStudy.Application.Learning;

public sealed record CurriculumSummaryDto(
    Guid Id,
    Guid PathId,
    int Number,
    string Title,
    string Level
);
