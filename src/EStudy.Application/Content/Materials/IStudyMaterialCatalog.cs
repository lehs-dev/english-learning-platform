using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialCatalog
{
    IReadOnlyDictionary<string, StudyVideo> Videos { get; }
    Task<StudyMaterial?> FindOriginalAsync(string id, CancellationToken ct);
    Task<VocabularyWord[]> ReadOriginalWordsAsync(CancellationToken ct);
}
