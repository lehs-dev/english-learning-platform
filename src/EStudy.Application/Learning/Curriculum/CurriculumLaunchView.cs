namespace EStudy.Application.Learning;

public sealed record CurriculumLaunchView(
    Guid AccountId,
    CurriculumLaunchTarget Target
);
