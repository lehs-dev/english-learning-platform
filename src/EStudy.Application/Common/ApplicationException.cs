namespace EStudy.Application.Common;

public sealed class UseCaseException(int status, string code, string message, IReadOnlyDictionary<string, object?>? details = null) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    // Extra Problem Details extensions, e.g. the mode of the session a
    // start conflicts with, so the client can offer the right next step.
    public IReadOnlyDictionary<string, object?>? Details { get; } = details;
}
public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
    // Reorder commit: persists section/lesson positions without tripping the
    // per-version/per-section unique Position index mid-write. The store
    // first shifts the version's positions out of the way in one statement,
    // then saves the new order — all inside one transaction.
    Task CommitReorderAsync(Guid courseId, CancellationToken ct);
}
