using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Engagement.Planning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Engagement.Planning;

internal sealed class TaskRepairStore(PlatformDbContext db) : ITaskRepairStore
{
    private IQueryable<StudyTask> Affected(long? lesson, long? asset) =>
        db.Set<StudyTask>()
            .FromSqlInterpolated(
                $"""
                SELECT t.* FROM study.Tasks t WHERE t.CancelledAt IS NULL AND t.CompletedAttemptId IS NULL
                AND (t.LessonId={lesson} OR EXISTS (SELECT 1 FROM catalog.Blocks b JOIN catalog.LessonVersions v ON v.Id=b.VersionId WHERE b.AssetId={asset} AND v.LessonId=t.LessonId))
                """
            )
            .AsNoTracking();

    public Task<Guid[]> OwnersAsync(
        long? lesson,
        long? asset,
        CancellationToken ct
    ) =>
        Affected(lesson, asset)
            .Select(x => x.LearnerId)
            .Distinct()
            .ToArrayAsync(ct);

    public Task<List<StudyTask>> MissingAsync(
        long? lesson,
        long? asset,
        CancellationToken ct
    )
    {
        var available = db.Database.SqlQueryRaw<long>(
            "SELECT LessonId AS Value FROM catalog.vAvailableLessons"
        );
        return Affected(lesson, asset)
            .Where(x => !available.Contains(x.LessonId))
            .OrderBy(x => x.Id)
            .ToListAsync(ct);
    }

    public Task<TaskCandidate?> AlternativeAsync(
        StudyTask t,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<TaskCandidate>(
                $"""
                SELECT TOP(1) a.LessonId,a.Minutes FROM catalog.vAvailableLessons a WITH(HOLDLOCK)
                JOIN catalog.Lessons l ON l.Id={t.LessonId} AND l.Module=a.Module
                CROSS APPLY(SELECT TOP(1) v.Id,v.Cefr FROM catalog.LessonVersions v WHERE v.LessonId=l.Id AND v.PublishedAt IS NOT NULL ORDER BY v.Id DESC) src
                WHERE a.ClassId IS NULL AND a.Cefr=src.Cefr AND a.LessonId<>l.Id
                AND EXISTS(SELECT 1 FROM catalog.VersionTopics x JOIN catalog.VersionTopics y ON y.TopicId=x.TopicId WHERE x.VersionId=src.Id AND y.VersionId=a.VersionId)
                AND NOT EXISTS(SELECT 1 FROM study.Tasks t WHERE t.LearnerId={t.LearnerId} AND t.StudyDate={t.StudyDate} AND t.LessonId=a.LessonId AND t.CancelledAt IS NULL)
                ORDER BY ABS(CONVERT(int,a.Minutes)-{t.BudgetMinutes}),a.LessonId
                """
            )
            .FirstOrDefaultAsync(ct);

    public async Task ResolveAsync(
        StudyTask t,
        TaskCandidate? candidate,
        DateTime utc,
        CancellationToken ct
    )
    {
        var resolution = candidate == null ? "Exempt" : "Replaced";
        if (
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE study.Tasks SET CancelledAt={utc},Resolution={resolution} WHERE Id={t.Id} AND Stamp={t.Stamp} AND CompletedAttemptId IS NULL AND CancelledAt IS NULL",
                ct
            ) != 1
        )
            throw new EStudy.Application.Common.UseCaseException(
                409,
                "resource.changed",
                "Task changed."
            );
        if (candidate != null)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT study.Tasks(PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes,ReplacesTaskId,SourceLessonId)
                SELECT PlanId,LearnerId,PathId,GroupId,{candidate.LessonId},StudyDate,SortNo,{candidate.Minutes},Id,PathLessonId FROM study.Tasks WHERE Id={t.Id}
                """,
                ct
            );
    }
}
