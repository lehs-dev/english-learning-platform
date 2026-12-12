using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public sealed record SaveStudyMaterialRequest(
    string? Id,
    string? Module,
    Guid? Revision,
    Guid? RequestId,
    StudyMaterialContent? Data
);
