using System.Text.Json;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Infrastructure.SelfStudy.Catalog.EmbeddedStudyCatalog;

namespace EStudy.Infrastructure.SelfStudy.Catalog;

public sealed class EmbeddedMaterialCatalog
{
    internal IReadOnlyDictionary<string, StudyMaterial> Lessons { get; }
    internal IReadOnlyDictionary<string, StudyVideo> Videos { get; }

    public EmbeddedMaterialCatalog()
    {
        using var stream =
            typeof(EmbeddedMaterialCatalog).Assembly.GetManifestResourceStream(
                "EStudy.Infrastructure.SelfStudy.Catalog.Data.study-materials.json"
            )!;
        var fixture = JsonSerializer.Deserialize<StudyMaterialCatalogDocument>(
            stream,
            Json
        )!;
        Lessons = fixture.Materials.ToDictionary(
            row => row.Id,
            StringComparer.Ordinal
        );
        Videos = fixture.Media.ToDictionary(
            row => row.Key,
            StringComparer.Ordinal
        );
    }
}
