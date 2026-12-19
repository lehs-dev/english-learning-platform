using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public interface ILessonStore
{
    Task<int> LastPositionAsync(long classId, CancellationToken ct);
    Task<long?> ClassIdAsync(long lessonId, CancellationToken ct);
    Task<Lesson?> LessonAsync(long id, CancellationToken ct);
    Task<LessonVersion?> VersionAsync(
        long lessonId,
        long versionId,
        CancellationToken ct
    );
    Task<LessonVersion?> LiveAsync(long lessonId, CancellationToken ct);
    Task<int> LastNumberAsync(long lessonId, CancellationToken ct);
    Task<bool> HasDraftAsync(long lessonId, CancellationToken ct);
    Task<IReadOnlyList<LessonPart>> PartsAsync(
        long versionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<Asset>> AssetsAsync(long[] ids, CancellationToken ct);
    Task<bool> HasIssuesAsync(long versionId, CancellationToken ct);
    Task ClearDraftAsync(LessonVersion version, CancellationToken ct);
    void Add(Lesson lesson);
    void Add(LessonVersion version);
    void Add(LessonBlock block);
    void Add(Choice choice);
    void Add(VersionTopic topic);
}
