namespace EStudy.Application.Learning;

public sealed record CurriculumSummaryResponse(
    Guid Id,
    Guid PathId,
    int Number,
    string Title,
    string Level
);
