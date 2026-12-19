using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Catalog;
using EStudy.Domain.Engagement.Planning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Engagement.Planning;

internal sealed class PlanningStore(
    PlatformDbContext db,
    ITaskRepairStore? repair = null
) : IPlanningStore
{
    private sealed record Options(string Minutes, byte[] Stamp);

    public async Task<PlanningSettings> SettingsAsync(CancellationToken ct)
    {
        var row = await db
            .Database.SqlQueryRaw<Options>(
                "SELECT Minutes,Stamp FROM study.PlanningOptions WHERE Id=1"
            )
            .SingleAsync(ct);
        return new(
            System.Text.Json.JsonSerializer.Deserialize<short[]>(row.Minutes)!,
            row.Stamp
        );
    }

    public async Task SetAsync(
        short[] minutes,
        byte[] stamp,
        CancellationToken ct
    )
    {
        var json = System.Text.Json.JsonSerializer.Serialize(minutes);
        if (
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE study.PlanningOptions SET Minutes={json} WHERE Id=1 AND Stamp={stamp}",
                ct
            ) != 1
        )
            throw new EStudy.Application.Common.UseCaseException(
                409,
                "resource.changed",
                "Refresh settings."
            );
    }

    public async Task<IReadOnlyList<PeriodRank>> RanksAsync(
        Guid actor,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<PeriodRank>(
                $"""
                SELECT RANK() OVER(ORDER BY x.Points DESC) AS [Rank],p.DisplayName,p.AvatarUrl,x.Points PeriodXp,
                1+v.TotalXp/200 LevelNo, CONVERT(bit,IIF(p.UserId={actor},1,0)) IsMe
                FROM (SELECT LearnerId,SUM(CONVERT(bigint,Points)) Points FROM study.XpEvents WHERE StudyDate>={from} AND StudyDate<{to} GROUP BY LearnerId) x
                JOIN study.vAccountLevels v ON v.LearnerId=x.LearnerId JOIN app.vActiveLearners a ON a.UserId=x.LearnerId
                JOIN app.Learners l ON l.UserId=x.LearnerId JOIN app.Profiles p ON p.UserId=x.LearnerId
                WHERE l.InRanking=1 ORDER BY x.Points DESC,p.UserId
                """
            )
            .ToListAsync(ct);

    private sealed record RemainingLevel(long PathId, byte Cefr);

    public async Task<ILookup<long, byte>> RemainingLevelsAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        // One snapshot for every starting level. Use the same eligibility rules as
        // RemainingAsync, which rechecks the actual lessons under the plan lock.
        var levels = await db
            .Database.SqlQuery<RemainingLevel>(
                $"""
                SELECT DISTINCT g.PathId, v.Cefr
                FROM catalog.Paths p
                JOIN catalog.PathGroups g ON g.PathId=p.Id
                JOIN catalog.PathItems i ON i.GroupId=g.Id
                JOIN catalog.vAvailableLessons v WITH(HOLDLOCK) ON v.LessonId=i.LessonId
                WHERE p.State='Live' AND p.Kind='Level' AND v.ClassId IS NULL
                  AND NOT EXISTS(SELECT 1 FROM study.vStudyCompletions a WHERE a.LearnerId={learner} AND a.LessonId=i.LessonId)
                """
            )
            .ToListAsync(ct);
        return levels.ToLookup(x => x.PathId, x => x.Cefr);
    }

    public async Task<IReadOnlyList<PlannedLesson>> RemainingAsync(
        Guid learner,
        long path,
        byte start,
        byte target,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<PlannedLesson>(
                $"""
                SELECT g.PathId,g.Id AS GroupId,i.LessonId,v.Minutes,i.DayHint
                FROM catalog.PathGroups g JOIN catalog.PathItems i ON i.GroupId=g.Id
                JOIN catalog.vAvailableLessons v WITH(HOLDLOCK) ON v.LessonId=i.LessonId
                WHERE g.PathId={path} AND v.ClassId IS NULL AND v.Cefr>{start} AND v.Cefr<={target}
                AND NOT EXISTS(SELECT 1 FROM study.vStudyCompletions a WHERE a.LearnerId={learner} AND a.LessonId=i.LessonId)
                ORDER BY g.SortNo,i.SortNo
                """
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LearningPathVersion>> PublishedAsync(
        CancellationToken ct
    ) =>
        await db.Set<LearningPathVersion>()
            .AsNoTracking()
            .Where(p => p.State == "Live")
            .OrderBy(p => p.Code)
            .ToListAsync(ct);

    public Task<LearningDay?> LastDayAsync(
        Guid learner,
        CancellationToken ct
    ) =>
        db.Set<LearningDay>()
            .Where(d => d.LearnerId == learner)
            .OrderByDescending(d => d.StudyDate)
            .FirstOrDefaultAsync(ct);

    public Task<StudyPlan?> ActiveAsync(Guid learner, CancellationToken ct) =>
        db.Set<StudyPlan>()
            .SingleOrDefaultAsync(
                p => p.LearnerId == learner && p.State == "Active",
                ct
            );

    public Task<StudyPlan?> EffectiveAsync(
        Guid learner,
        DateOnly day,
        CancellationToken ct
    ) =>
        db.Set<StudyPlan>()
            .Where(p => p.LearnerId == learner && p.StartsOn <= day)
            .OrderByDescending(p => p.StartsOn)
            .ThenByDescending(p => p.Id)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> PathKeyAsync(long id, CancellationToken ct) =>
        db.Set<LearningPathVersion>()
            .Where(p => p.Id == id)
            .Select(p => (Guid?)p.PathKey)
            .SingleOrDefaultAsync(ct);

    public Task<LearningPathVersion?> PathAsync(
        long id,
        CancellationToken ct
    ) =>
        db.Set<LearningPathVersion>()
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<PlannedLesson>> LessonsAsync(
        long pathId,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<PlannedLesson>(
                $"""
                SELECT g.PathId,g.Id AS GroupId,i.LessonId,v.Minutes,i.DayHint
                FROM catalog.PathGroups g JOIN catalog.PathItems i ON i.GroupId=g.Id
                JOIN catalog.vAvailableLessons v WITH (HOLDLOCK) ON v.LessonId=i.LessonId
                WHERE g.PathId={pathId} AND v.ClassId IS NULL
                ORDER BY g.SortNo,i.SortNo
                """
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<StudyTask>> FutureAsync(
        long planId,
        DateOnly date,
        CancellationToken ct
    ) =>
        await db.Set<StudyTask>()
            .Where(t =>
                t.PlanId == planId
                && t.StudyDate > date
                && t.CancelledAt == null
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<StudyTask>> TasksAsync(
        Guid learner,
        DateOnly date,
        CancellationToken ct
    ) =>
        await db.Set<StudyTask>()
            .Where(t =>
                t.LearnerId == learner
                && t.StudyDate == date
                && t.CancelledAt == null
            )
            .OrderBy(t => t.SortNo)
            .ToListAsync(ct);

    public Task<StudyTask?> PendingTaskAsync(
        Guid learner,
        long lessonId,
        long? taskId,
        DateOnly? today,
        CancellationToken ct
    )
    {
        var pending = db.Set<StudyTask>()
            .Where(t =>
                t.LearnerId == learner
                && t.LessonId == lessonId
                && t.CompletedAttemptId == null
                && t.CancelledAt == null
            );
        return taskId.HasValue
            ? pending.SingleOrDefaultAsync(t => t.Id == taskId, ct)
            : pending
                .Where(t => t.StudyDate == today)
                .OrderByDescending(t => t.PlanId)
                .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<TaskProgress>> ProgressAsync(
        Guid learner,
        long? planId,
        CancellationToken ct
    )
    {
        FormattableString query =
            repair == null
                ? (FormattableString)$"""
                    SELECT CAST(NULL AS bigint) ReplacesTaskId,CAST(0 AS bit) Exempt,t.Id AS StudyTaskId,t.PlanId,t.LessonId,t.StudyDate,t.SortNo,t.BudgetMinutes,
                        t.CompletedAttemptId,a.EndedAt AS CompletedAt,d.StudyDate AS CompletedOn,t.Stamp,COALESCE(v.Title,N'Bài học') AS Title
                    FROM study.Tasks t
                    LEFT JOIN study.Attempts a ON a.Id=t.CompletedAttemptId
                    OUTER APPLY (SELECT TOP 1 Title FROM catalog.LessonVersions WHERE LessonId=t.LessonId AND (Id=a.VersionId OR State='Live') ORDER BY Id DESC) v
                    LEFT JOIN study.StudyDays d ON d.LearnerId=t.LearnerId AND a.EndedAt>=d.StartUtc AND a.EndedAt<d.EndUtc
                    WHERE t.LearnerId={learner} AND t.CancelledAt IS NULL AND ({planId} IS NULL OR t.PlanId={planId})
                    ORDER BY t.StudyDate,t.PlanId,t.SortNo
                    """
                : $"""
                    SELECT t.ReplacesTaskId,CONVERT(bit,IIF(t.Resolution='Exempt',1,0)) Exempt,t.Id AS StudyTaskId,t.PlanId,t.LessonId,t.StudyDate,t.SortNo,t.BudgetMinutes,
                        t.CompletedAttemptId,a.EndedAt AS CompletedAt,d.StudyDate AS CompletedOn,t.Stamp,COALESCE(v.Title,N'Bài học') AS Title
                    FROM study.Tasks t
                    LEFT JOIN study.Attempts a ON a.Id=t.CompletedAttemptId
                    OUTER APPLY (SELECT TOP 1 Title FROM catalog.LessonVersions WHERE LessonId=t.LessonId AND (Id=a.VersionId OR State='Live') ORDER BY Id DESC) v
                    LEFT JOIN study.StudyDays d ON d.LearnerId=t.LearnerId AND a.EndedAt>=d.StartUtc AND a.EndedAt<d.EndUtc
                    WHERE t.LearnerId={learner} AND (t.CancelledAt IS NULL OR t.Resolution='Exempt') AND ({planId} IS NULL OR t.PlanId={planId})
                    ORDER BY t.StudyDate,t.PlanId,t.SortNo
                    """;
        var rows = await db
            .Database.SqlQuery<TaskProgress>(query)
            .ToListAsync(ct);
        return rows.Select(t =>
                t with
                {
                    CompletedAt = t.CompletedAt is DateTime at
                        ? DateTime.SpecifyKind(at, DateTimeKind.Utc)
                        : null,
                }
            )
            .ToList();
    }

    public Task<int> StreakAsync(
        Guid learner,
        DateOnly through,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<int>(
                $"""
                SELECT COUNT(*) AS [Value] FROM (
                    SELECT StudyDate,ROW_NUMBER() OVER (ORDER BY StudyDate DESC) AS n
                    FROM study.StudyDays WHERE LearnerId={learner} AND CheckedInAt IS NOT NULL AND StudyDate<={through}
                ) days WHERE DATEDIFF(day,StudyDate,{through})=n-1
                """
            )
            .SingleAsync(ct);

    public Task<bool> HasPendingAsync(long planId, CancellationToken ct) =>
        db.Set<StudyTask>()
            .AnyAsync(
                t =>
                    t.PlanId == planId
                    && t.CancelledAt == null
                    && t.CompletedAttemptId == null,
                ct
            );

    public void Add(LearningDay day) => db.Add(day);

    public void Add(StudyPlan plan) => db.Add(plan);

    public void Add(IEnumerable<StudyTask> tasks) => db.AddRange(tasks);
}
