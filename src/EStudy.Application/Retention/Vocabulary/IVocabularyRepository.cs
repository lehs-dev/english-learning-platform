using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public interface IVocabularyRepository
{
    Task<VocabularyEntry?> FindEntryAsync(Guid entryId, CancellationToken ct);
    Task<LearnerVocabulary?> FindAsync(
        Guid userId,
        Guid entryId,
        CancellationToken ct
    );
    void Add(LearnerVocabulary item);
}
