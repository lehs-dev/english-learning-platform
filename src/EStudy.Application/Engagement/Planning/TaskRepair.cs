using EStudy.Application.Common;

namespace EStudy.Application.Engagement.Planning;

public sealed class TaskRepair(
    IPlatformSession session,
    ITaskRepairStore store,
    IPlanningStore plans,
    StudyAwards awards,
    TimeProvider clock
)
{
    public async Task<IReadOnlySet<Guid>> LockAsync(
        long? lesson,
        long? asset,
        CancellationToken ct
    )
    {
        var owners = await store.OwnersAsync(lesson, asset, ct);
        foreach (var id in owners.Order())
            await session.LockAsync($"learner:{id:D}", ct);
        return owners.ToHashSet();
    }

    public async Task RepairAsync(
        long? lesson,
        long? asset,
        IReadOnlySet<Guid> owners,
        CancellationToken ct
    )
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var tasks = await store.MissingAsync(lesson, asset, ct);
        foreach (var task in tasks)
        {
            if (!owners.Contains(task.LearnerId))
                throw new UseCaseException(
                    409,
                    "resource.changed",
                    "Retry after schedule update."
                );
            var candidate = await store.AlternativeAsync(task, ct);
            await store.ResolveAsync(task, candidate, now, ct);
        }
        foreach (var owner in tasks.Select(x => x.LearnerId).Distinct())
        {
            var day = await plans.LastDayAsync(owner, ct);
            if (
                day?.CheckedInAt != null
                && day.Contains(now)
                && tasks.Any(x =>
                    x.LearnerId == owner && x.StudyDate == day.StudyDate
                )
            )
                await awards.DailyAsync(day, now, ct);
        }
    }
}
