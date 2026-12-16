using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.SelfStudy;

namespace EStudy.Infrastructure.SelfStudy.Catalog;

public sealed class EmbeddedStudyCatalog : IVocabularyActivityCatalog
{
    internal static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );
    private readonly StudyCatalogDocument fixture;
    private readonly Dictionary<
        (string Id, string Mode),
        StudyActivityDefinition
    > activities;
    internal readonly Dictionary<string, VocabularyWord> Words;
    internal readonly Dictionary<string, VocabularyWord> WordsByTerm;

    public EmbeddedStudyCatalog()
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream(
                "EStudy.Infrastructure.SelfStudy.Catalog.Data.catalog.json"
            )!;
        fixture = JsonSerializer.Deserialize<StudyCatalogDocument>(
            stream,
            Json
        )!;
        activities = fixture.Activities.ToDictionary(a => (a.Id, a.Mode));
        Words = fixture.Words.ToDictionary(w => w.Id);
        WordsByTerm = fixture.Words.ToDictionary(
            w => w.En,
            StringComparer.OrdinalIgnoreCase
        );
    }

    public StudyActivityDefinition? FindTemplate(string mode) =>
        Find("tu-vung", mode);

    public IReadOnlyDictionary<string, VocabularyWord> OriginalWords => Words;

    internal StudyActivityDefinition? Find(string id, string mode) =>
        activities.GetValueOrDefault((id, mode));

    internal IEnumerable<StudyActivityDefinition> Activities =>
        fixture.Activities;

    internal IEnumerable<StudyActivityDefinition> LessonActivities(string id) =>
        fixture.Activities.Where(activity => activity.Id == id);

    public IReadOnlyList<StudyPlanItem> Plan =>
        fixture
            .Plan.Select(row => new StudyPlanItem(
                row[0].GetString()!,
                row[1].GetString()!,
                row[2].GetString()!,
                row[3].GetInt32()
            ))
            .ToArray();
}
