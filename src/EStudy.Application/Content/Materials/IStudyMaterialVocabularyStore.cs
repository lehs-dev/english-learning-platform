using EStudy.Domain.Retention;

namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialVocabularyStore
{
    Task<VocabularyEntry?> FindAsync(Guid id, CancellationToken ct);
    void Add(VocabularyEntry entry);
}
