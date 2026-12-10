using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public enum PublicationLock { Shared, Exclusive }

public sealed record ActivePublication(PublicationWindow Window, int VersionNumber, bool IsBlocked = false);

public interface ICoursePublications
{
    Task<Guid?> FindCourseIdAsync(Guid versionId, CancellationToken ct);
    Task<ActivePublication?> FindActiveAsync(Guid courseId, CancellationToken ct);
    Task<int?> FindLatestArchivedNumberAsync(Guid courseId, CancellationToken ct) => Task.FromResult<int?>(null);
    Task<T> InTransactionAsync<T>(Guid courseId, PublicationLock mode, Func<Task<T>> operation, CancellationToken ct);
    void Add(PublicationWindow window);
}
