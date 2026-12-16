using EStudy.Application.Content.Materials;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;

namespace EStudy.Infrastructure.Content.Materials;

internal sealed class SqlStudyMaterialVocabularyStore(StudyDbContext db)
    : IStudyMaterialVocabularyStore
{
    public async Task<VocabularyEntry?> FindAsync(
        Guid id,
        CancellationToken ct
    ) => await db.Set<VocabularyEntry>().FindAsync([id], ct);

    public void Add(VocabularyEntry entry) => db.Add(entry);
}
