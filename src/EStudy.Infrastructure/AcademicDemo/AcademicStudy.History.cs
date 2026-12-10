using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStudy
{
    private sealed record StoredHistory(Guid Id, string? Payload, string? Title, string? CourseTitle,
        DateTimeOffset? StartedAt, DateTimeOffset CompletedAt, decimal? Percent);

    public async Task<object> HistoryAsync(Guid learner, int page, int pageSize, bool details,
        string? module, string? scope, string? activity, string? mode, CancellationToken ct)
    {
        if (page is < 1 or > 1000000 || pageSize is < 1 or > 50 || module?.Length > 40 ||
            scope?.Length > 240 || activity?.Length > 240 || mode?.Length > 40)
            throw Invalid("Bộ lọc lịch sử chưa hợp lệ.");
        var includeCourses = !details && module is (null or "" or "Course") && string.IsNullOrEmpty(scope) &&
            string.IsNullOrEmpty(activity) && string.IsNullOrEmpty(mode);
        var rows = await ReadHistoryAsync(learner, (page - 1) * pageSize, pageSize + 1, includeCourses,
            module ?? "", scope ?? "", activity ?? "", mode ?? "", ct);
        var items = rows.Take(pageSize).Select(row => details ? Project(Decode<State>(row.Payload!)) : Summarize(row));
        return new { items, page, pageSize, hasMore = rows.Count > pageSize };
    }

    private async Task<IReadOnlyList<StoredHistory>> ReadHistoryAsync(Guid learner, int skip, int take,
        bool includeCourses, string module, string scope, string activity, string mode, CancellationToken ct) =>
        await db.Database.SqlQuery<StoredHistory>($"""
            SELECT [Id], [Payload], [Title], [CourseTitle], [StartedAt], [CompletedAt], [Percent]
            FROM (
                SELECT s.[Id], s.[Payload], CAST(NULL AS nvarchar(160)) AS [Title], CAST(NULL AS nvarchar(160)) AS [CourseTitle],
                    CAST(NULL AS datetimeoffset) AS [StartedAt], CONVERT(datetimeoffset, JSON_VALUE(s.[Payload], '$.completedAt')) AS [CompletedAt],
                    CAST(NULL AS decimal(9, 6)) AS [Percent]
                FROM [academic].[Sessions] AS s
                WHERE s.[LearnerId] = {learner} AND JSON_VALUE(s.[Payload], '$.status') = N'Completed'
                    AND ({module} = N'' OR JSON_VALUE(s.[Payload], '$.activity.module') = {module})
                    AND ({scope} = N'' OR LEFT(JSON_VALUE(s.[Payload], '$.activity.id'), LEN({scope})) COLLATE Latin1_General_100_BIN2 = {scope})
                    AND ({activity} = N'' OR JSON_VALUE(s.[Payload], '$.activity.id') COLLATE Latin1_General_100_BIN2 = {activity})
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
            """).ToListAsync(ct);

    private static HistoryItem Summarize(StoredHistory row)
    {
        if (row.Payload is null)
            return new(row.Id, row.Title!, row.CourseTitle, "Course", row.CompletedAt,
                DurationSeconds(row.StartedAt!.Value, row.CompletedAt), row.Percent);
        var state = Decode<State>(row.Payload);
        return new(row.Id, state.Activity.Title, null, state.Activity.Module, row.CompletedAt,
            SessionDurationSeconds(state, row.CompletedAt), Grade(state).Percent);
    }
}
