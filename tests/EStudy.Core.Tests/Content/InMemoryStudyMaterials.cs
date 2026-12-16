using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content.Materials;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Core.Tests.Content;

internal sealed class InMemoryStudyMaterials
    : IStudyMaterialPersistence,
        IStudyMaterialCatalog,
        IStudyMaterialReader,
        IStudyMaterialVocabularyStore
{
    private Dictionary<string, StudyMaterialState> states = new(
        StringComparer.Ordinal
    );
    private Dictionary<Guid, VocabularyEntry> vocabulary = [];
    internal Dictionary<string, StudyMaterial> Originals { get; } =
        new(StringComparer.Ordinal);
    internal Dictionary<string, StudyVideo> VideoFixtures { get; } =
        new(StringComparer.Ordinal);
    internal List<string> AdditionalTerms { get; } = [];
    internal List<StudyMaterialAudit> Audits { get; } = [];
    internal int Count => states.Count;
    internal int VocabularyCount => vocabulary.Count;
    internal int Writes { get; private set; }
    internal int Commits { get; private set; }
    internal bool FailSave { get; set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }
    public IReadOnlyDictionary<string, StudyVideo> Videos => VideoFixtures;

    public IReadOnlyDictionary<string, StudyMaterial> Lessons => Originals;

    public IEnumerable<StudyActivityDefinition> LessonActivities(string id) =>
        [];

    public Task<Dictionary<string, StudyMaterial>> OriginalsAsync(
        CancellationToken ct
    ) => Task.FromResult(Originals);

    public Task<Dictionary<string, StudyMaterialState>> ReadStatesAsync(
        string? module,
        CancellationToken ct
    ) =>
        Task.FromResult(
            states
                .Values.Where(row => module is null || row.Module == module)
                .ToDictionary(row => row.Id, Copy)
        );

    internal Dictionary<string, string[]> PinnedModes { get; } = [];

    public Task<Dictionary<string, string[]>> OpenModesAsync(
        Guid learner,
        CancellationToken ct
    ) => Task.FromResult(PinnedModes);

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        var before = states.ToDictionary(
            pair => pair.Key,
            pair => Copy(pair.Value),
            StringComparer.Ordinal
        );
        var vocabularyBefore = new Dictionary<Guid, VocabularyEntry>(
            vocabulary
        );
        var auditsBefore = Audits.ToArray();
        var writesBefore = Writes;
        LastTransaction = new(
            () => Commits++,
            () =>
            {
                states = before;
                vocabulary = vocabularyBefore;
                Audits.Clear();
                Audits.AddRange(auditsBefore);
                Writes = writesBefore;
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task<StudyMaterialState?> FindAsync(
        string id,
        CancellationToken ct
    ) =>
        Task.FromResult(
            states.TryGetValue(id, out var state) ? Copy(state) : null
        );

    public Task<IReadOnlyList<string>> ReadOtherVocabularyTermsAsync(
        string id,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<string>>(
            states
                .Values.Where(state =>
                    state.Id != id && state.Module == "Vocabulary"
                )
                .SelectMany(state =>
                    new[] { state.DraftJson, state.PublishedJson }
                )
                .Select(StudyMaterialContentCodec.Decode)
                .Select(content => content?.Word?.Term)
                .OfType<string>()
                .Concat(AdditionalTerms)
                .ToArray()
        );

    public Task SaveAsync(
        StudyMaterialState state,
        StudyMaterialAudit audit,
        CancellationToken ct
    )
    {
        if (FailSave)
            throw new IOException("Injected material write failure.");
        states[state.Id] = Copy(state);
        Audits.Add(audit);
        Writes++;
        return Task.CompletedTask;
    }

    public Task<StudyMaterial?> FindOriginalAsync(
        string id,
        CancellationToken ct
    ) => Task.FromResult(Originals.GetValueOrDefault(id));

    public Task<VocabularyWord[]> ReadOriginalWordsAsync(
        CancellationToken ct
    ) => Task.FromResult<VocabularyWord[]>([]);

    public Task<VocabularyEntry?> FindAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(vocabulary.GetValueOrDefault(id));

    public void Add(VocabularyEntry entry) => vocabulary.Add(entry.Id, entry);

    private static StudyMaterialState Copy(StudyMaterialState state) =>
        JsonSerializer.Deserialize<StudyMaterialState>(
            JsonSerializer.Serialize(state)
        )!;
}
