namespace EStudy.Infrastructure.SelfStudy.Dashboard;

internal sealed record StudyModuleStatistics(
    string Module,
    int Completed,
    int InProgress,
    int Earned,
    int Total
);
