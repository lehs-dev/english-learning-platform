using EStudy.Application.Common;

namespace EStudy.Application.Analytics;

public sealed record TeacherAnalyticsVersion(Guid Id, string Title, int Number);
public sealed record TeacherAnalyticsPage(IReadOnlyList<TeacherAnalyticsVersion> Items, int Page, bool HasMore);
public sealed record TeacherAnalyticsRelease(Guid CourseVersionId, DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc, decimal? CompletionRatePercent, decimal? ErrorRatePercent);
public sealed record SealAnalyticsInput(Guid ExpectedAccountId, Guid CourseVersionId, int Year, int Month, string? Reason);
public interface ITeacherAnalytics
{
    Task<TeacherAnalyticsPage> VersionsAsync(int page, CancellationToken ct);
    Task<TeacherAnalyticsRelease> ReadAsync(Guid versionId, int year, int month, CancellationToken ct);
    Task<TeacherAnalyticsRelease> SealAsync(SealAnalyticsInput input, CancellationToken ct);
}

public sealed class TeacherAnalyticsUseCases(ITeacherAnalytics store)
{
    public Task<TeacherAnalyticsPage> VersionsAsync(int page, CancellationToken ct)
    {
        if (page is < 1 or > 10000)
            throw new UseCaseException(400, "analytics.invalid_page", "Invalid page.");
        return store.VersionsAsync(page, ct);
    }
    public Task<TeacherAnalyticsRelease> ReadAsync(Guid versionId, int year, int month, CancellationToken ct) =>
        store.ReadAsync(versionId, year, month, ct);
    public Task<TeacherAnalyticsRelease> SealAsync(SealAnalyticsInput input, CancellationToken ct)
    {
        var reason = input.Reason?.Trim();
        if (input.ExpectedAccountId == Guid.Empty || input.CourseVersionId == Guid.Empty || reason is not { Length: > 0 and <= 500 })
            throw new UseCaseException(400, "analytics.invalid_seal", "Account, version and a reason are required.");
        return store.SealAsync(input with { Reason = reason }, ct);
    }
}
