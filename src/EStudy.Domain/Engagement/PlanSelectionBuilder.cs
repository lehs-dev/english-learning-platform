using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// A single selection state is shared by all ordered source pages. Streaming
// callers do not need to buffer the entire bank, enrollment or curriculum.
public sealed class PlanSelectionBuilder
{
    private readonly int budget;
    private readonly DateTimeOffset now;
    private readonly List<PlanTask> output;
    private readonly HashSet<string> seen;
    private readonly Dictionary<string, PlanTask> prior;
    private readonly List<PlanSkip> skipped = [];
    private long used;

    public PlanSelectionBuilder(
        int budgetSeconds,
        IEnumerable<PlanTask> previous,
        DateTimeOffset observedAt
    )
    {
        if (budgetSeconds <= 0)
            throw new DomainException(
                "plan.invalid_budget",
                "Positive budget required."
            );
        budget = budgetSeconds;
        now = observedAt;
        var old = previous.ToArray();
        output = old.Where(t => t.Status is "Completed" or "InProgress")
            .ToList();
        used = output.Sum(t => (long)t.Target.Seconds!.Value);
        seen = output
            .Select(t => t.Target.Scope)
            .ToHashSet(StringComparer.Ordinal);
        prior = old.Where(t => t.Status is "Pending" or "Unavailable")
            .ToDictionary(t => t.Target.Scope, StringComparer.Ordinal);
    }

    public long RemainingSeconds => Math.Max(0, budget - used);

    public void Consider(PlanCandidate candidate)
    {
        if (!seen.Add(candidate.Scope))
            return;
        if (candidate.Seconds is not > 0)
        {
            skipped.Add(new(candidate.Scope, "missing_estimate"));
            return;
        }
        var existing = prior.GetValueOrDefault(candidate.Scope);
        var same =
            existing is not null
            && existing.Target.Kind == candidate.Kind
            && existing.Target.TargetId == candidate.TargetId
            && existing.Target.CurriculumItemId == candidate.CurriculumItemId;
        var seconds = same
            ? existing!.Target.Seconds!.Value
            : candidate.Seconds.Value;
        if (seconds > RemainingSeconds)
        {
            skipped.Add(new(candidate.Scope, "budget"));
            return;
        }
        output.Add(
            existing is null
                ? new(Guid.NewGuid(), candidate, now, "Pending")
                : existing with
                {
                    Target = candidate with { Seconds = seconds },
                    Status = "Pending",
                    AddedAt =
                        existing.Status == "Unavailable" || !same
                            ? now
                            : existing.AddedAt,
                    Reason = null,
                }
        );
        used += seconds;
    }

    public PlanSelection Finish()
    {
        var selectedIds = output.Select(t => t.Id).ToHashSet();
        return new(
            output
                .Concat(
                    prior
                        .Values.Where(t => !selectedIds.Contains(t.Id))
                        .Select(t =>
                            t with
                            {
                                Status = "Unavailable",
                                Reason = t.Reason ?? "not_selected",
                            }
                        )
                )
                .ToArray(),
            skipped.ToArray()
        );
    }
}
