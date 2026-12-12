namespace EStudy.Application.Analytics;

public interface IAdminAnalytics
{
    Task<AdminAnalyticsResult> ReadAsync(
        string? preset,
        string? from,
        string? to,
        CancellationToken ct
    );
}
