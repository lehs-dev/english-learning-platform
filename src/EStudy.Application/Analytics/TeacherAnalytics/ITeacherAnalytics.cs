namespace EStudy.Application.Analytics;

public interface ITeacherAnalytics
{
    Task<TeacherAnalyticsPage> VersionsAsync(int page, CancellationToken ct);
    Task<TeacherAnalyticsRelease> ReadAsync(
        Guid versionId,
        int year,
        int month,
        CancellationToken ct
    );
    Task<TeacherAnalyticsRelease> SealAsync(
        SealAnalyticsInput input,
        CancellationToken ct
    );
}
