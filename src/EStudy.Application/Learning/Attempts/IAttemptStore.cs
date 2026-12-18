using EStudy.Domain.Learning.Attempts;

namespace EStudy.Application.Learning.Attempts;

public interface IAttemptStore
{
    Task<IReadOnlyList<LessonProgress>> ProgressAsync(
        Guid learner,
        CancellationToken ct
    );
    Task<LearningAttempt?> FindAsync(
        Guid learnerId,
        long attemptId,
        CancellationToken ct
    );
    Task<LearningAttempt?> OpenAsync(
        Guid learnerId,
        long lessonId,
        CancellationToken ct
    );
    Task<string?> CompletionReceiptAsync(
        Guid learnerId,
        long attemptId,
        CancellationToken ct
    );
    Task<AttemptAction?> ReceiptAsync(
        Guid learnerId,
        string requestKey,
        CancellationToken ct
    );
    Task<IReadOnlyList<BlockResult>> ResultsAsync(
        long attemptId,
        CancellationToken ct
    );
    void Touch(LearningAttempt attempt);
    void Add(LearningAttempt attempt);
    void Add(BlockResult result);
    void Add(AttemptAction action);
}
