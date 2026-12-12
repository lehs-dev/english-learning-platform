namespace EStudy.Application.Retention;

public interface IReviewStore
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

    // Explicit transaction boundary invoked by the application. Compare the
    // owner's current revision and suspension state, update the existing
    // LearnerVocabulary, insert immutable log + key/hash in one transaction.
    // Return false only for known revision/key conflicts, after rollback and
    // clearing tracking; unexpected failures propagate. Unique (id, key)
    // is authoritative, with ordinal/case-sensitive key semantics.
    Task<bool> TryCommitReviewAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        string requestKey,
        string payloadHash,
        ReviewResult result,
        CancellationToken ct
    );
}
