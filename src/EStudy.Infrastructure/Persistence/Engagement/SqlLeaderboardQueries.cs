using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlLeaderboardQueries(
    StudyDbContext db,
    LeaderboardAliases aliases
) : ILeaderboardQueries
{
    public async Task<LeaderboardSlice> RankAsync(
        Guid learnerId,
        LeaderboardPeriod period,
        int offset,
        int pageSize,
        CancellationToken ct
    )
    {
        var start = period.StartUtc ?? DateTimeOffset.MinValue;
        var end = period.EndUtcExclusive ?? DateTimeOffset.MaxValue;
        var lastPosition = offset + pageSize;
        var rows = await db
            .Database.SqlQuery<LeaderboardRankedRow>(
                $"""
                WITH Totals AS (
                    SELECT xp.LearnerId, SUM(CONVERT(bigint, xp.Delta)) AS Score
                    FROM engagement.XpLedger xp
                    WHERE xp.OccurredAt >= {start} AND xp.OccurredAt < {end}
                    GROUP BY xp.LearnerId
                    HAVING SUM(CONVERT(bigint, xp.Delta)) > 0
                ), Ranked AS (
                    SELECT t.LearnerId, t.Score,
                        CASE WHEN p.LeaderboardDisplayMode = N'ShowName' THEN p.LeaderboardDisplayName END AS DisplayName,
                        RANK() OVER (ORDER BY t.Score DESC) AS [Rank],
                        ROW_NUMBER() OVER (ORDER BY t.Score DESC, t.LearnerId) AS Position
                    FROM Totals t
                    INNER JOIN dbo.AspNetUsers u ON u.Id = t.LearnerId AND u.EmailConfirmed = 1
                    INNER JOIN [identity].LearningProfiles p ON p.UserId = t.LearnerId
                    LEFT JOIN [identity].AccountStates a ON a.UserId = t.LearnerId
                    WHERE (a.UserId IS NULL OR (a.AccountKind = N'Learner' AND a.ActivationState = N'Active' AND a.IsSuspended = 0))
                      AND NOT EXISTS (
                          SELECT 1 FROM engagement.LeaderboardModerationEvents m
                          WHERE m.LearnerId = t.LearnerId AND m.Excluded = 1
                            AND NOT EXISTS (SELECT 1 FROM engagement.LeaderboardModerationEvents n WHERE n.PreviousEventId = m.Id)
                      )
                )
                SELECT LearnerId, Score, DisplayName, [Rank], Position
                FROM Ranked
                WHERE (Position > {offset} AND Position <= {lastPosition
                    + 1}) OR LearnerId = {learnerId}
                ORDER BY Position
                """
            )
            .ToListAsync(ct);
        var page = rows.Where(row =>
                row.Position > offset && row.Position <= lastPosition
            )
            .Select(ToView)
            .ToArray();
        var own = rows.SingleOrDefault(row => row.LearnerId == learnerId);
        return new LeaderboardSlice(
            page,
            own is null ? null : ToView(own),
            rows.Any(row => row.Position == lastPosition + 1)
        );

        RankedLearner ToView(LeaderboardRankedRow row) =>
            new(
                row.Rank,
                row.DisplayName ?? aliases.For(row.LearnerId, period),
                row.Score,
                row.LearnerId == learnerId
            );
    }
}
