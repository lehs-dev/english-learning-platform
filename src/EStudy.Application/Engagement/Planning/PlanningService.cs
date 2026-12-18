using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Catalog;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Identity.Profiles;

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
    public async Task<PlanningSettings> ConfigureAsync(
        Guid actor,
        short[] minutes,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        if (
            minutes.Length is < 1 or > 48
            || minutes.Any(n => n is < 5 or > 480)
            || minutes.Distinct().Count() != minutes.Length
        )
            throw new UseCaseException(
                422,
                "planning.invalid_minutes",
                "Invalid daily budget."
            );
        await plans.SetAsync(minutes.Order().ToArray(), stamp, ct);
        session.Audit(
            actor,
            "planning.configure",
            "PlanningOptions",
            "1",
            null,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        return await plans.SettingsAsync(ct);
    }

    public async Task<StudyPlan> SetupAsync(
        Guid learner,
        byte start,
        byte target,
        short minutes,
        byte[]? stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireAsync(learner, ct);
        if (
            !(await plans.SettingsAsync(ct)).MinutesPerDayOptions.Contains(
                minutes
            )
        )
            throw new UseCaseException(
                422,
                "planning.invalid_minutes",
                "Choose an available daily budget."
            );
        var active = await plans.ActiveAsync(learner, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        // P05 still exposes today's plan after it is finished. Verify that
        // revision before allowing the next schedule to replace the goal.
        var displayed = active
            ?? await plans.EffectiveAsync(
                learner,
                DateOnly.FromDateTime(now.AddHours(7)),
                ct
            );
        PlatformConcurrency.Check(displayed?.Stamp, stamp);
        foreach (
            var path in (await plans.PublishedAsync(ct))
                .Where(p =>
                    p.Kind == "Level"
                    && p.MinLevel <= Math.Max(1, (int)start)
                    && p.MaxLevel == target
                    && start < target
                )
                .OrderByDescending(p => p.MinLevel)
                .ThenBy(p => p.Id)
        )
        {
            await session.LockAsync($"path:{path.PathKey:D}", ct);
            if ((await plans.PathAsync(path.Id, ct))?.State != "Live")
                continue;
            var remaining = await plans.RemainingAsync(
                learner,
                path.Id,
                start,
                target,
                ct
            );
            if (
                remaining.Count == 0
                || (
                    start == 0
                    && !await HasFirstLessonsAsync(learner, path.Id, ct)
                )
            )
                continue;
            var profile = await profiles.LearnerAsync(learner, ct);
            var preferences = new LearnerPreferences(
                start == 0 ? null : start,
                target,
                minutes,
                Accent: profile?.Accent ?? "US",
                Goal: profile?.Goal,
                InRanking: profile?.InRanking ?? false,
                AllowFriendRequests: profile?.AllowFriendRequests ?? true
            );
            if (profile == null)
                profiles.Add(LearnerProfile.Onboard(learner, preferences, now));
            else
                profile.Change(preferences);
            await session.SaveAsync(ct);
            var plan = await ChooseAsync(
                learner,
                path.Id,
                active?.Stamp,
                ct,
                remaining
            );
            await tx.CommitAsync(ct);
            return plan;
        }
        throw new UseCaseException(
            422,
            "planning.no_matching_path",
            "No published lessons match this goal."
        );
    }

    private async Task<bool> HasFirstLessonsAsync(
        Guid learner,
        long path,
        CancellationToken ct
    ) => (await plans.RemainingAsync(learner, path, 0, 1, ct)).Count > 0;

    public async Task<Dictionary<byte, byte[]>> AvailableAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var paths = (await plans.PublishedAsync(ct))
            .Where(p => p.Kind == "Level")
            .ToArray();
        var options = new Dictionary<byte, byte[]>();
        for (byte start = 0; start < 6; start++)
        {
            var valid = new SortedSet<byte>();
            foreach (
                var path in paths.Where(p =>
                    p.MinLevel <= Math.Max(1, (int)start) && p.MaxLevel > start
                )
            )
            {
                if (
                    start == 0
                    && !await HasFirstLessonsAsync(learner, path.Id, ct)
                )
                    continue;
                if (
                    (
                        await plans.RemainingAsync(
                            learner,
                            path.Id,
                            start,
                            path.MaxLevel,
                            ct
                        )
                    ).Count > 0
                )
                    valid.Add(path.MaxLevel);
            }
            if (valid.Count > 0)
                options.Add(start, valid.ToArray());
        }
        return options;
    }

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
        CancellationToken ct,
        IReadOnlyList<PlannedLesson>? selected = null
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
        var lessons = selected ?? await plans.LessonsAsync(pathId, ct);
        var startsOn =
            active != null
            || (
                selected != null
                && await plans.EffectiveAsync(learner, day.StudyDate, ct)
                    != null
            )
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
