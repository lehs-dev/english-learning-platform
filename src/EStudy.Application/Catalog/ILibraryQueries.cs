using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public interface ILibraryQueries
{
    Task<List<Topic>> TopicsAsync(string? module, CancellationToken ct);
    Task<List<PublishedLesson>> PublishedAsync(CancellationToken ct);
    Task<List<VersionTopic>> TopicsForAsync(
        long[] versions,
        CancellationToken ct
    );
    Task<List<StudioLesson>> StudioAsync(
        Guid editor,
        bool all,
        CancellationToken ct
    );
}
