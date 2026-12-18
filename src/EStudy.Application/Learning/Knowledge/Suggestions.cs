using EStudy.Application.Common;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Learning.Knowledge;

namespace EStudy.Application.Learning.Knowledge;

public sealed class Suggestions(
    IPlanningStore plans,
    IEvidenceStore evidence,
    ISuggestionStore store,
    IAttemptLessons materials,
    IPlatformSession session
)
{
    public async Task<List<PracticeOption>> RelatedAsync(
        Guid owner,
        long unit,
        CancellationToken ct
    )
    {
        List<PracticeOption> choices = [];
        var states = await evidence.SummariesAsync(owner, ct);
        foreach (
            var option in (await store.OptionsAsync(owner, null, ct))
                .Where(x =>
                    x.UnitId == unit
                    && (
                        x.PrerequisiteId == null
                        || states.Any(h =>
                            h.UnitId == x.PrerequisiteId && h.Correct > 0
                        )
                    )
                )
                .OrderBy(x => x.LastPracticed)
                .ThenBy(x => x.LessonId)
                .ThenBy(x => x.Mode, StringComparer.Ordinal)
                .DistinctBy(x => (x.LessonId, x.Mode))
        )
        {
            if (await CanPracticeAsync(option, ct))
                choices.Add(option);
            if (choices.Count == 5)
                break;
        }
        return choices;
    }

    private async Task<bool> CanPracticeAsync(
        PracticeOption option,
        CancellationToken ct
    )
    {
        try
        {
            var material = await materials.MaterialAsync(option.VersionId, ct);
            return StudyModePolicy.Resolve(material, option.Mode, "Practice")
                == option.Mode;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    public async Task<StudyWindow> ForAsync(
        Guid owner,
        DateOnly day,
        CancellationToken ct
    )
    {
        var plan = await plans.EffectiveAsync(owner, day, ct);
        var tasks = (await plans.TasksAsync(owner, day, ct))
            .Where(t => t.CancelledAt == null)
            .ToList();
        var budget = Math.Max(
            0,
            (plan?.DailyMinutes ?? await store.MinutesAsync(owner, ct))
                - tasks.Sum(t => t.BudgetMinutes)
        );
        var result = new StudyWindow(day, budget, []);
        if (budget == 0)
            return result;
        var states = await evidence.SummariesAsync(owner, ct);
        var needs = states
            .Where(s =>
                s.Skill != "Review"
                && (s.NextReview <= day || s.LastOutcome == "Miss")
            )
            .OrderByDescending(s => s.LastOutcome == "Miss" && s.Misses > 1)
            .ThenBy(s => s.NextReview)
            .ThenBy(s => s.UnitId)
            .ToList();
        if (needs.Count == 0)
            return result;
        var options = await store.OptionsAsync(owner, day, ct);
        var occupied = tasks.Select(t => t.LessonId).ToHashSet();
        foreach (var s in needs)
        {
            if (result.Suggestions.Any(x => x.Target.UnitId == s.UnitId))
                continue;
            var choices = options
                .Where(x =>
                    x.UnitId == s.UnitId
                    && x.Minutes <= budget
                    && !occupied.Contains(x.LessonId)
                    && x.LastPracticed != day
                    && (plan == null || x.Level <= plan.GoalLevel)
                    && (
                        x.PrerequisiteId == null
                        || states.Any(h =>
                            h.UnitId == x.PrerequisiteId && h.Correct > 0
                        )
                    )
                )
                .OrderBy(x => x.LastPracticed)
                .ThenByDescending(x =>
                    EvidenceRule.Skill(x.Mode, x.Kind) == s.Skill
                )
                .ThenByDescending(x => x.Minutes)
                .ThenBy(x => x.LessonId)
                .ThenBy(x => x.Mode, StringComparer.Ordinal);
            foreach (var x in choices)
            {
                if (!await CanPracticeAsync(x, ct))
                    continue;
                result.Suggestions.Add(
                    new(
                        s,
                        x,
                        s.LastOutcome == "Miss"
                            ? (s.Misses >= 2 ? "Repeat" : "Repair")
                            : "Due"
                    )
                );
                occupied.Add(x.LessonId);
                budget -= x.Minutes;
                break;
            }
            if (budget <= 0 || result.Suggestions.Count == 3)
                break;
        }
        return result;
    }

    public async Task SkipAsync(
        Guid owner,
        DateOnly day,
        long unit,
        CancellationToken ct
    )
    {
        await session.LockAsync($"suggestions:{owner}", ct);
        if (
            !(await ForAsync(owner, day, ct)).Suggestions.Any(x =>
                x.Target.UnitId == unit
            )
        )
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh your daily suggestions."
            );
        await store.SkipAsync(owner, unit, day, ct);
    }
}
