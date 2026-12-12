namespace EStudy.Application.Retention;

public interface IVocabularyReviewStore
{
    // No independent vocabulary bank: these ports adapt UC-10's LearnerVocabulary.
    Task<ReviewTarget?> FindOwnedAsync(
        Guid userId,
        Guid id,
        CancellationToken ct
    );
    Task<RecordedReview?> FindRecordedAsync(
        Guid userId,
        Guid id,
        string requestKey,
        CancellationToken ct
    );
}
