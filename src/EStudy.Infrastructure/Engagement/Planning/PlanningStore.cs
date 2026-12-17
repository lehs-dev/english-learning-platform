using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Catalog;
using EStudy.Domain.Engagement.Planning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Engagement.Planning;

internal sealed class PlanningStore(PlatformDbContext db) : IPlanningStore
{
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
