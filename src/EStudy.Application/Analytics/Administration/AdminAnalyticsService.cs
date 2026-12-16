using EStudy.Application.Identity;

namespace EStudy.Application.Analytics;

public sealed class AdminAnalyticsService(
    IAdminAnalyticsQueries queries,
    IAuthorizationContext authorization,
    AccountGovernanceAuthority authority,
    TimeProvider clock
) : IAdminAnalytics
{
    public async Task<AdminAnalyticsResult> ReadAsync(
        string? preset,
        string? from,
        string? to,
        CancellationToken ct
    )
    {
        await using var transaction = await authorization.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ReadAnalytics,
            false,
            false,
            ct
        );
        // The explicit AllLearners scope governs this report. Historical facts
        // retain their original cohort after withdrawal or suspension.
        if (!actor.Scopes.Contains(UserManagementScope.AllLearners))
            throw AccountGovernanceAuthority.Denied();
        var window = AdminAnalyticsWindow.Parse(
            preset,
            from,
            to,
            clock.GetUtcNow()
        );
        var result = await queries.ReadAsync(window, ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
