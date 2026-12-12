using EStudy.Application.Analytics;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlAdminAnalyticsQueries(StudyDbContext db)
    : IAdminAnalyticsQueries
{
    public async Task<AdminAnalyticsResult> ReadAsync(
        AdminAnalyticsWindow window,
        CancellationToken ct
    )
    {
        var enrollments = await db
            .Enrollments.AsNoTracking()
            .LongCountAsync(
                enrollment =>
                    enrollment.EnrolledAt >= window.FromUtc
                    && enrollment.EnrolledAt < window.ToUtc,
                ct
            );
        var sessions = await db
            .Sessions.AsNoTracking()
            .LongCountAsync(
                session =>
                    session.StartedAt >= window.FromUtc
                    && session.StartedAt < window.ToUtc,
                ct
            );
        return new(window.FromUtc, window.ToUtc, enrollments, sessions);
    }
}
