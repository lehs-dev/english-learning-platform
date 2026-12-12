namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record DraftInput(
    string? Id,
    string? Module,
    Guid? Revision,
    Guid? RequestId,
    StudyMaterialContent? Data
);
