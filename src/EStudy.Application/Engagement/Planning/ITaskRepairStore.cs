using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public interface ITaskRepairStore
{
    Task<Guid[]> OwnersAsync(long? lesson, long? asset, CancellationToken ct);
    Task<List<StudyTask>> MissingAsync(
        long? lesson,
        long? asset,
        CancellationToken ct
    );
    Task<TaskCandidate?> AlternativeAsync(StudyTask task, CancellationToken ct);
    Task ResolveAsync(
        StudyTask task,
        TaskCandidate? replacement,
        DateTime utc,
        CancellationToken ct
    );
}
