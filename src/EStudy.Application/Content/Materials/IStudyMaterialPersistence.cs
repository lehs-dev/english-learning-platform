using EStudy.Application.Common;

namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialPersistence
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task<StudyMaterialState?> FindAsync(string id, CancellationToken ct);
    Task<IReadOnlyList<string>> ReadOtherVocabularyTermsAsync(
        string id,
        CancellationToken ct
    );
    Task SaveAsync(
        StudyMaterialState state,
        StudyMaterialAudit audit,
        CancellationToken ct
    );
}
