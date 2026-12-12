namespace EStudy.Application.Analytics;

public interface IAdminAnalyticsQueries
{
    Task<AdminAnalyticsResult> ReadAsync(
        AdminAnalyticsWindow window,
        CancellationToken ct
    );
}
