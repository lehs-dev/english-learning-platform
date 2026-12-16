using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public interface IVocabularyReviewPersistence
{
    Task<LearnerVocabulary?> FindForUpdateAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        CancellationToken ct
    );
    void AddLog(
        ReviewResult result,
        string requestKey,
        string payloadHash,
        Guid previousRevision
    );
    void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    );
    Task<bool> TrySaveAsync(CancellationToken ct);
}
