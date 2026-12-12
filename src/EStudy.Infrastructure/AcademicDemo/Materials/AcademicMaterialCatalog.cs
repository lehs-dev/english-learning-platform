using System.Text.Json;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicMaterialCatalog
{
    internal IReadOnlyDictionary<string, StudyMaterial> Lessons { get; }
    internal IReadOnlyDictionary<string, StudyVideo> Videos { get; }

    public AcademicMaterialCatalog()
    {
        using var stream =
            typeof(AcademicMaterialCatalog).Assembly.GetManifestResourceStream(
                "EStudy.Infrastructure.AcademicDemo.study-materials.json"
            )!;
        var fixture = JsonSerializer.Deserialize<MaterialFixture>(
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
