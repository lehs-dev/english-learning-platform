namespace EStudy.Application.Content;

public interface ICourseOrderCommit
{
    Task CommitReorderAsync(Guid versionId, CancellationToken ct);
}
