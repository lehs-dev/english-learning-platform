using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Catalog;
using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public sealed class PlanningService(
    IPlatformSession session,
    StudyCalendar calendar,
    IPlanningStore plans,
    IProfileStore profiles,
    StudyAwards awards,
    TimeProvider clock
)
{
    public static IReadOnlyList<int> MinutesPerDayOptions { get; } =
    [30, 60, 120];

    public async Task<IReadOnlyDictionary<byte, byte[]>> TargetsAsync(
        CancellationToken ct
    )
    {
        var paths = (await plans.PublishedAsync(ct))
            .Where(p => p.Kind == "Level")
            .ToList();
        var result = new SortedDictionary<byte, byte[]>();
        for (byte start = 1; start < 6; start++)
        {
            var targets = paths
                .Where(p => p.MinLevel <= start && p.MaxLevel > start)
                .Select(p => p.MaxLevel)
                .Distinct()
                .Order()
                .ToArray();
            if (targets.Length > 0)
                result.Add(start, targets);
        }
        return result;
    }

    public async Task<IReadOnlyList<LearningPathVersion>> PathsAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        var list = await plans.PublishedAsync(ct);
        await tx.CommitAsync(ct);
        return list;
    }

    public async Task<StudyPlan> ChooseAsync(
        Guid learner,
        long pathId,
        byte[]? stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var day = await calendar.CurrentAsync(learner, now, ct);
        var active = await plans.ActiveAsync(learner, ct);
        PlatformConcurrency.Check(active?.Stamp, stamp);
        var profile = await profiles.LearnerAsync(learner, ct)
            ?? throw new UseCaseException(
                403,
                "learner.onboarding_required",
                "Complete onboarding first."
            );
        var key = await plans.PathKeyAsync(pathId, ct)
            ?? throw new UseCaseException(
                404,
                "planning.path_missing",
                "Path not found."
            );
        await session.LockAsync($"path:{key:D}", ct);
        var path = await plans.PathAsync(pathId, ct)
            ?? throw new UseCaseException(
                404,
                "planning.path_missing",
                "Path not found."
            );
        var lessons = await plans.LessonsAsync(pathId, ct);
        var startsOn =
            active != null
            || (await plans.TasksAsync(learner, day.StudyDate, ct)).Count > 0
                ? day.StudyDate.AddDays(1)
                : day.StudyDate;
        var plan = StudyPlan.Start(profile, path, startsOn, now);
        if (active != null)
        {
            active.Replace(
                await plans.FutureAsync(active.Id, day.StudyDate, ct),
                day.StudyDate,
                now
            );
            await session.SaveAsync(ct);
        }
        plans.Add(plan);
        await session.SaveAsync(ct);
        plans.Add(plan.Schedule(lessons));
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return plan;
    }

    public async Task<StudySchedule> TodayAsync(
        Guid learner,
        bool checkIn,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var day = await calendar.CurrentAsync(learner, now, ct);
        var points = 0;
        if (checkIn)
        {
            day.CheckIn(now);
            await session.SaveAsync(ct);
            points = await awards.DailyAsync(day, now, ct);
        }
        var active = await plans.ActiveAsync(learner, ct);
        var schedule = new StudySchedule(
            day,
            await plans.EffectiveAsync(learner, day.StudyDate, ct),
            active?.StartsOn > day.StudyDate ? active : null,
            await plans.TasksAsync(learner, day.StudyDate, ct),
            points,
            await plans.StreakAsync(
                learner,
                day.CheckedInAt.HasValue
                    ? day.StudyDate
                    : day.StudyDate.AddDays(-1),
                ct
            )
        );
        await tx.CommitAsync(ct);
        return schedule;
    }

    public async Task<PlanProgress> ProgressAsync(
        Guid learner,
        long? planId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        var day = await calendar.CurrentAsync(
            learner,
            clock.GetUtcNow().UtcDateTime,
            ct
        );
        var result = new PlanProgress(
            day.StudyDate,
            await plans.ProgressAsync(learner, planId, ct)
        );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<StudyPlan> FinishAsync(
        Guid learner,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        var plan = await plans.ActiveAsync(learner, ct)
            ?? throw new UseCaseException(
                404,
                "planning.missing",
                "No active plan."
            );
        PlatformConcurrency.Check(plan.Stamp, stamp);
        plan.Finish(await plans.HasPendingAsync(plan.Id, ct));
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return plan;
    }

    private async Task RequireAsync(Guid learner, CancellationToken ct)
    {
        await session.LockAsync($"learner:{learner:D}", ct);
        await session.RequireAsync(learner, "study.learn", ct);
    }
}
