using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherApplicationStore
{
    Task<bool> IsActiveLearnerAsync(Guid learnerId, CancellationToken ct);
    Task<TeacherApplication?> LatestAsync(Guid learnerId, CancellationToken ct);
    Task<TeacherApplication?> FindOwnedAsync(
        Guid learnerId,
        Guid id,
        CancellationToken ct
    );
    Task<T> InLearnerTransactionAsync<T>(
        Guid learnerId,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct
    );
    void Add(TeacherApplication application);
    Task<TeacherApplicationQueuePage> QueueAsync(
        Guid reviewerId,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<TeacherApplication?> PendingForReviewAsync(
        Guid reviewerId,
        Guid id,
        CancellationToken ct
    );
}
