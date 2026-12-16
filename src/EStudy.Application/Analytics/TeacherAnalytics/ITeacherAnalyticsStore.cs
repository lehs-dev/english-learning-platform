using EStudy.Domain.Content;

namespace EStudy.Application.Analytics;

public interface ITeacherAnalyticsStore
{
    Task<IReadOnlyList<TeacherAnalyticsVersion>> ReadVersionsAsync(
        Guid teacherId,
        int offset,
        int limit,
        CancellationToken ct
    );
    Task<Guid?> FindScopedCourseAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    );
    Task<Guid?> FindPublishedCourseAsync(Guid versionId, CancellationToken ct);
    Task<bool> IsScopedVersionAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    );
    Task<bool> IsPublishedVersionAsync(Guid versionId, CancellationToken ct);
    Task<TeacherAnalyticsSeal?> ReadSealAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    );
    Task<AnalyticsCounts> ReadCountsAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    );
    void AddSeal(TeacherAnalyticsSeal seal);
}
