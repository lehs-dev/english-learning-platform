using EStudy.Application.Common;

namespace EStudy.Application.Analytics;

public sealed class TeacherAnalyticsUseCases(ITeacherAnalytics store)
{
    public Task<TeacherAnalyticsPage> VersionsAsync(
        int page,
        CancellationToken ct
    )
    {
        if (page is < 1 or > 10000)
            throw new UseCaseException(
                400,
                "analytics.invalid_page",
                "Invalid page."
            );
        return store.VersionsAsync(page, ct);
    }

    public Task<TeacherAnalyticsRelease> ReadAsync(
        Guid versionId,
        int year,
        int month,
        CancellationToken ct
    ) => store.ReadAsync(versionId, year, month, ct);

    public Task<TeacherAnalyticsRelease> SealAsync(
        SealAnalyticsInput input,
        CancellationToken ct
    )
    {
        var reason = input.Reason?.Trim();
        if (
            input.ExpectedAccountId == Guid.Empty
            || input.CourseVersionId == Guid.Empty
            || reason is not { Length: > 0 and <= 500 }
        )
            throw new UseCaseException(
                400,
                "analytics.invalid_seal",
                "Account, version and a reason are required."
            );
        return store.SealAsync(input with { Reason = reason }, ct);
    }
}
