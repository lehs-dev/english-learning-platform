using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<PlanTaskKind>))]
public enum PlanTaskKind
{
    Resume, Assignment, DueReview, CurriculumLesson, EnrollmentLesson, NewVocabulary
}

public sealed record PlanCandidate(PlanTaskKind Kind, string Scope, string Title, int? Seconds, Guid TargetId,
    Guid? CourseVersionId = null, Guid? LessonId = null, Guid? EnrollmentId = null, Guid? CycleRevision = null,
    Guid? CurriculumVersionId = null, Guid? ChapterId = null, Guid? CurriculumItemId = null);
public sealed record PlanTask(Guid Id, PlanCandidate Target, DateTimeOffset AddedAt, string Status, Guid? CompletionFactId = null,
    string? Reason = null);
public sealed record PlanSkip(string Scope, string Reason);
public sealed record PlanSelection(IReadOnlyList<PlanTask> Tasks, IReadOnlyList<PlanSkip> Skipped);

public static class PlanDurationV1
{
    public const string Version = "duration/1";
    public static int? Activity(string schema, int? authoredSeconds = null)
    {
        int? fallback = schema switch
        {
            "instruction/1" => 60,
            "mcq/1" => 30,
            "fill-blank/1" => 45,
            "typing/1" or "typing/2" => 60,
            "quiz/1" => 180,
            _ => null
        };
        return fallback is null ? null : authoredSeconds is > 0 ? authoredSeconds : fallback;
    }
    public static int? Lesson(IEnumerable<int?> activities)
    {
        long total = 0;
        foreach (var seconds in activities)
        {
            if (seconds is not > 0)
                return null;
            total += seconds.Value;
            if (total > int.MaxValue)
                return null;
        }
        return total > 0 ? (int)total : null;
    }
    public const int DueReviewSeconds = 30;
    public const int NewVocabularySeconds = 60;
}

public static class DailyPlanner
{
    public const string Version = "planner/1";
    // Sources arrive in policy order, with stable tie-breaks applied by the projection.
    // Historical unavailable tasks never consume budget; completed/in-progress tasks do.
    public static PlanSelection Select(int budgetSeconds, IEnumerable<PlanCandidate> candidates,
        IEnumerable<PlanTask> previous, DateTimeOffset now)
    {
        var selection = new Selection(budgetSeconds, previous, now);
        foreach (var candidate in candidates)
            selection.Consider(candidate);
        return selection.Finish();
    }

    // A single selection state is shared by all ordered source pages. Streaming
    // callers do not need to buffer the entire bank, enrollment or curriculum.
    public sealed class Selection
    {
        private readonly int budget;
        private readonly DateTimeOffset now;
        private readonly List<PlanTask> output;
        private readonly HashSet<string> seen;
        private readonly Dictionary<string, PlanTask> prior;
        private readonly List<PlanSkip> skipped = [];
        private long used;

        public Selection(int budgetSeconds, IEnumerable<PlanTask> previous, DateTimeOffset observedAt)
        {
            if (budgetSeconds <= 0)
                throw new DomainException("plan.invalid_budget", "Positive budget required.");
            budget = budgetSeconds;
            now = observedAt;
            var old = previous.ToArray();
            output = old.Where(t => t.Status is "Completed" or "InProgress").ToList();
            used = output.Sum(t => (long)t.Target.Seconds!.Value);
            seen = output.Select(t => t.Target.Scope).ToHashSet(StringComparer.Ordinal);
            prior = old.Where(t => t.Status is "Pending" or "Unavailable").ToDictionary(t => t.Target.Scope, StringComparer.Ordinal);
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
            var same = existing is not null && existing.Target.Kind == candidate.Kind && existing.Target.TargetId == candidate.TargetId
                && existing.Target.CurriculumItemId == candidate.CurriculumItemId;
            var seconds = same ? existing!.Target.Seconds!.Value : candidate.Seconds.Value;
            if (seconds > RemainingSeconds)
            {
                skipped.Add(new(candidate.Scope, "budget"));
                return;
            }
            output.Add(existing is null ? new(Guid.NewGuid(), candidate, now, "Pending") :
                existing with
                {
                    Target = candidate with { Seconds = seconds },
                    Status = "Pending",
                    AddedAt = existing.Status == "Unavailable" || !same ? now : existing.AddedAt,
                    Reason = null
                });
            used += seconds;
        }

        public PlanSelection Finish()
        {
            var selectedIds = output.Select(t => t.Id).ToHashSet();
            return new(output.Concat(prior.Values.Where(t => !selectedIds.Contains(t.Id))
                .Select(t => t with { Status = "Unavailable", Reason = t.Reason ?? "not_selected" })).ToArray(), skipped.ToArray());
        }
    }
}
