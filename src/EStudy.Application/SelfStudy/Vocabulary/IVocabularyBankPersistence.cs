using EStudy.Application.Common;
using EStudy.Domain.Retention;

namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyBankPersistence
{
    Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<LearnerVocabulary[]> ReadSavedCardsAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<LearnerVocabulary[]> ReadCardsForUpdateAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<VocabularyEntry[]> ReadActiveEntriesAsync(
        Guid[] entryIds,
        CancellationToken ct
    );
    void Add(LearnerVocabulary card);
    Task<bool> TrySaveAsync(CancellationToken ct);
}
