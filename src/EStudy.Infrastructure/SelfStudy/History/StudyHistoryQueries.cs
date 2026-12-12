using EStudy.Application.SelfStudy;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Dashboard;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.SelfStudyErrors;
using static EStudy.Application.SelfStudy.StudySessionProjection;
using static EStudy.Domain.SelfStudy.StudyCalendar;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.History;

public sealed class StudyHistoryQueries(StudyDbContext db)
    : IStudyHistoryQueries
{
    internal async Task<StudyHistoryItem[]> RecentAsync(
        Guid learner,
        CancellationToken ct
    ) =>
        (await ReadHistoryAsync(learner, 0, 150, true, "", "", "", "", ct))
            .Select(Summarize)
            .ToArray();

    internal async Task<
        Dictionary<string, StudyModuleStatistics>
    > ReadModuleStatisticsAsync(Guid learner, CancellationToken ct) =>
        await db
            .Database.SqlQuery<StudyModuleStatistics>(
                $"""
                SELECT fact.Module,
                    SUM(CASE WHEN fact.Status = N'Completed' THEN 1 ELSE 0 END) AS Completed,
                    SUM(CASE WHEN fact.Status = N'InProgress' THEN 1 ELSE 0 END) AS InProgress,
                    SUM(COALESCE(scores.Earned, 0)) AS Earned, SUM(scores.Total) AS Total
                FROM academic.Sessions s
                CROSS APPLY (SELECT JSON_VALUE(s.Payload, '$.activity.module') AS Module,
                    JSON_VALUE(s.Payload, '$.status') AS Status) fact
                OUTER APPLY (
                    SELECT COUNT(*) AS Total, SUM(TRY_CONVERT(int, JSON_VALUE(answer.[value], '$.earned'))) AS Earned
                    FROM OPENJSON(s.Payload, '$.activity.items') item
                    LEFT JOIN OPENJSON(s.Payload, '$.answers') answer ON answer.[key] = JSON_VALUE(item.[value], '$.id')
                    WHERE fact.Status = N'Completed' AND JSON_VALUE(item.[value], '$.type') IN (N'text', N'choice')
                ) scores
                WHERE s.LearnerId = {learner} AND fact.Status IN (N'Completed', N'InProgress') AND fact.Module IS NOT NULL
                GROUP BY fact.Module
                """
            )
            .ToDictionaryAsync(row => row.Module, ct);

    public async Task<object> HistoryAsync(
        Guid learner,
        int page,
        int pageSize,
        bool details,
        string? module,
        string? scope,
        string? activity,
        string? mode,
        CancellationToken ct
    )
    {
        if (
            page is < 1 or > 1000000
            || pageSize is < 1 or > 50
            || module?.Length > 40
            || scope?.Length > 240
            || activity?.Length > 240
            || mode?.Length > 40
        )
            throw Invalid("Bộ lọc lịch sử chưa hợp lệ.");
        var includeCourses =
            !details
            && module is (null or "" or "Course")
            && string.IsNullOrEmpty(scope)
            && string.IsNullOrEmpty(activity)
            && string.IsNullOrEmpty(mode);
        var rows = await ReadHistoryAsync(
            learner,
            (page - 1) * pageSize,
            pageSize + 1,
            includeCourses,
            module ?? "",
            scope ?? "",
            activity ?? "",
            mode ?? "",
            ct
        );
        var items = rows.Take(pageSize)
            .Select(row =>
                details
                    ? (object)Project(Decode<SelfStudySession>(row.Payload!))
                    : Summarize(row)
            );
        return new
        {
            items,
            page,
            pageSize,
            hasMore = rows.Count > pageSize,
        };
    }

    public async Task<object> HistoryDetailAsync(
        Guid learner,
        Guid id,
        CancellationToken ct
    )
    {
        var row = await db.Set<SelfStudySessionRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.LearnerId == learner && s.Id == id, ct)
            ?? throw Missing();
        var state = Decode<SelfStudySession>(row.Payload);
        if (state.Status != "Completed")
            throw Missing();
        var learnerLedger = db.Set<XpLedgerEntry>()
            .AsNoTracking()
            .Where(grant => grant.LearnerId == learner);
        var awards = learnerLedger.Where(grant =>
            grant.AcademicSessionId == id
        );
        if (state.Activity.Mode == "review" && state.Answers.Count > 0)
        {
            // The shared review engine attaches DueReview XP to its review log.
            var requests = state
                .Answers.Keys.Select(itemId =>
                    StudyReviewIdentity.RequestKey(id, itemId)
                )
                .ToArray();
            var reviews = db.Set<VocabularyReviewLog>()
                .Where(review => requests.Contains(review.RequestKey))
                .Select(review => (Guid?)review.Id);
            awards = awards.Concat(
                learnerLedger.Where(grant =>
                    grant.ReviewLogId.HasValue
                    && reviews.Contains(grant.ReviewLogId)
                )
            );
        }
        var xpAwards = await awards
            .GroupBy(grant => grant.Kind)
            .Select(items => new
            {
                Kind = items.Key,
                Delta = items.Sum(grant => grant.Delta),
            })
            .ToListAsync(ct);
        return new
        {
            session = Project(state),
            xpAwards = xpAwards.Select(award => new
            {
                kind = award.Kind.ToString(),
                award.Delta,
            }),
            xpReason = state.XpReason.ToString(),
        };
    }

    private async Task<IReadOnlyList<StoredStudyHistory>> ReadHistoryAsync(
        Guid learner,
        int skip,
        int take,
        bool includeCourses,
        string module,
        string scope,
        string activity,
        string mode,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<StoredStudyHistory>(
                $"""
                SELECT [Id], [Payload], [Title], [CourseTitle], [StartedAt], [CompletedAt], [Percent]
                FROM (
                    SELECT s.[Id], s.[Payload], CAST(NULL AS nvarchar(160)) AS [Title], CAST(NULL AS nvarchar(160)) AS [CourseTitle],
                        CAST(NULL AS datetimeoffset) AS [StartedAt], CONVERT(datetimeoffset, JSON_VALUE(s.[Payload], '$.completedAt')) AS [CompletedAt],
                        CAST(NULL AS decimal(9, 6)) AS [Percent]
                    FROM [academic].[Sessions] AS s
                    WHERE s.[LearnerId] = {learner} AND JSON_VALUE(s.[Payload], '$.status') = N'Completed'
                        AND ({module} = N'' OR JSON_VALUE(s.[Payload], '$.activity.module') = {module})
                        AND ({scope} = N'' OR LEFT(JSON_VALUE(s.[Payload], '$.activity.id'), LEN({scope})) COLLATE Latin1_General_100_BIN2 = {scope})
                        AND ({activity} = N'' OR JSON_VALUE(s.[Payload], '$.activity.id') COLLATE Latin1_General_100_BIN2 = {activity}
                            OR LEFT(JSON_VALUE(s.[Payload], '$.activity.id'), LEN({activity}) + 7) COLLATE Latin1_General_100_BIN2
                                = CONCAT({activity}, N':retry:'))
                        AND ({mode} = N'' OR JSON_VALUE(s.[Payload], '$.activity.mode') COLLATE Latin1_General_100_BIN2 = {mode})
                    UNION ALL
                    SELECT s.[Id], NULL, s.[LessonTitle], v.[Title], s.[StartedAt], s.[CompletedAt], c.[ScorePercent]
                    FROM [learning].[Sessions] AS s
                    INNER JOIN [learning].[Enrollments] AS e ON e.[Id] = s.[EnrollmentId] AND e.[CourseVersionId] = s.[CourseVersionId]
                    INNER JOIN [content].[CourseVersions] AS v ON v.[Id] = s.[CourseVersionId]
                    INNER JOIN [learning].[SessionCompletions] AS c ON c.[SessionId] = s.[Id]
                    WHERE {includeCourses} = 1 AND e.[UserId] = {learner} AND s.[Status] = N'Completed'
                        AND s.[CompletedAt] IS NOT NULL
                ) AS history
                WHERE [CompletedAt] IS NOT NULL
                ORDER BY [CompletedAt] DESC, [Id]
                OFFSET {skip} ROWS FETCH NEXT {take} ROWS ONLY
                """
            )
            .ToListAsync(ct);

    private static StudyHistoryItem Summarize(StoredStudyHistory row)
    {
        if (row.Payload is null)
            return new(
                row.Id,
                row.Title!,
                row.CourseTitle,
                "Course",
                row.CompletedAt,
                DurationSeconds(row.StartedAt!.Value, row.CompletedAt),
                row.Percent
            );
        var state = Decode<SelfStudySession>(row.Payload);
        return new(
            row.Id,
            state.Activity.Title,
            null,
            state.Activity.Module,
            row.CompletedAt,
            state.DurationUntil(row.CompletedAt),
            state.Grade().Percent,
            state.Activity.Mode,
            state.IsRetry
        );
    }
}
