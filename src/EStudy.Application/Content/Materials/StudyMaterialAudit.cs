namespace EStudy.Application.Content.Materials;

public sealed record StudyMaterialAudit(
    Guid ActorId,
    StudyMaterialChange Change,
    string Title
);
