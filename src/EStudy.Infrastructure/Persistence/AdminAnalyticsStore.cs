using EStudy.Application.Analytics;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class AdminAnalyticsStore(
    StudyDbContext db,
    GovernanceAuthority authority,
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
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ReadAnalytics,
            false,
            false,
            ct
        );
        // Enrollment is a committed Learner fact. The existing explicit AllLearners
        // scope is the only supported Admin analytics scope; no arbitrary selectors.
        // Do not reclassify historical facts on withdrawal or suspension.
        if (!actor.Scopes.Contains(UserManagementScope.AllLearners))
            throw GovernanceAuthority.Denied();
        var window = AdminAnalyticsWindow.Parse(
            preset,
            from,
            to,
            clock.GetUtcNow()
        );
        var enrollments = await db
            .Enrollments.AsNoTracking()
            .LongCountAsync(
                e =>
                    e.EnrolledAt >= window.FromUtc
                    && e.EnrolledAt < window.ToUtc,
                ct
            );
        var sessions = await db
            .Sessions.AsNoTracking()
            .LongCountAsync(
                s =>
                    s.StartedAt >= window.FromUtc && s.StartedAt < window.ToUtc,
                ct
            );
        await tx.CommitAsync(ct);
        return new(window.FromUtc, window.ToUtc, enrollments, sessions);
    }
}
