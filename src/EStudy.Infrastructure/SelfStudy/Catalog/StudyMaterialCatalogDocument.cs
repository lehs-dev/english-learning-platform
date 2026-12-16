using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Infrastructure.SelfStudy.Catalog;

internal sealed record StudyMaterialCatalogDocument(
    StudyMaterial[] Materials,
    StudyVideo[] Media
);
