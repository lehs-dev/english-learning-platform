namespace EStudy.Application.Learning;

public sealed record CurriculumLaunchResponse(
    Guid AccountId,
    CurriculumLaunchTarget Target
);
