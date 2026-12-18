using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public interface ILearningPathStore
{
    Task<List<LearningPathVersion>> DraftsAsync(CancellationToken ct);
    Task<LearningPathVersion?> LatestAsync(Guid key, CancellationToken ct);
    Task<LearningPathVersion?> LiveAsync(Guid key, CancellationToken ct);
    Task<LearningPathVersion?> FindAsync(
        Guid key,
        long id,
        CancellationToken ct
    );
    Task<IReadOnlyList<PathGroup>> GroupsAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<PathItem>> ItemsAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<Lesson>> LessonsAsync(long[] ids, CancellationToken ct);
    Task<bool> AllAvailableAsync(long id, CancellationToken ct);
    void Add(LearningPathVersion path);
    void Add(PathGroup group);
    void Add(PathItem item);
}
