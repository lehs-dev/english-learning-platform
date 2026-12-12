using EStudy.Domain.Curricula;

namespace EStudy.Application.Learning;

public interface ICurriculumSelections
{
    Task<LearnerPathSelection?> FindActiveAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<CurriculumVersion?> FindSelectableVersionAsync(
        Guid versionId,
        DateTimeOffset now,
        CancellationToken ct
    );
    void Add(LearnerPathSelection selection);

    // Serialize changes for one learner before reading the active selection and roll back on failure.
    Task<T> InTransactionAsync<T>(
        Guid learnerId,
        Func<Task<T>> operation,
        CancellationToken ct
    );
}
