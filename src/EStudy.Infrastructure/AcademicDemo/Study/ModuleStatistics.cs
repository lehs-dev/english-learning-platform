namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record ModuleStatistics(
    string Module,
    int Completed,
    int InProgress,
    int Earned,
    int Total
);
