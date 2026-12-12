using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public sealed record StudyMaterialDetailResponse(
    StudyMaterialSummary Item,
    StudyMaterialContent Data
);
