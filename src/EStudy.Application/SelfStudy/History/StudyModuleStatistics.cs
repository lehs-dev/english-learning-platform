namespace EStudy.Application.SelfStudy;

public sealed record StudyModuleStatistics(
    string Module,
    int Completed,
    int InProgress,
    int Earned,
    int Total
);
