namespace EStudy.Application.SelfStudy.Catalog;

public sealed record StudyModuleProgress(
    string Module,
    int Completed,
    int? Total
);
