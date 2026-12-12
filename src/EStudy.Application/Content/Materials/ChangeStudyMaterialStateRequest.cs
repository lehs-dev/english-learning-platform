namespace EStudy.Application.Content.Materials;

public sealed record ChangeStudyMaterialStateRequest(
    string? Id,
    Guid? Revision
);
