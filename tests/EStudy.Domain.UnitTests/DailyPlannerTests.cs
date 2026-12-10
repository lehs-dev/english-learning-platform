using EStudy.Domain.Engagement;

namespace EStudy.Domain.UnitTests;

public sealed class DailyPlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    private static PlanCandidate Candidate(string scope, int? seconds, PlanTaskKind kind = PlanTaskKind.EnrollmentLesson) =>
        new(kind, scope, scope, seconds, Guid.NewGuid());

    [Theory]
    [InlineData("instruction/1", 60)]
    [InlineData("mcq/1", 30)]
    [InlineData("fill-blank/1", 45)]
    [InlineData("typing/1", 60)]
    public void DurationRuleIsPinned(string schema, int seconds)
    {
        Assert.Equal(seconds, PlanDurationV1.Activity(schema));
        Assert.Equal(17, PlanDurationV1.Activity(schema, 17));
        Assert.Equal(seconds, PlanDurationV1.Activity(schema, 0));
        Assert.Equal("duration/1", PlanDurationV1.Version);
    }

    [Fact]
    public void MissingEstimateAndBudgetDoNotPreventLaterEligibleTask()
    {
        Assert.Null(PlanDurationV1.Activity("unsupported/1"));
        Assert.Null(PlanDurationV1.Activity("unsupported/1", 60));
        Assert.Null(PlanDurationV1.Lesson([60, null, 30]));
        Assert.Null(PlanDurationV1.Lesson([]));
        Assert.Equal(195, PlanDurationV1.Lesson([60, 30, 45, 60]));
        var resume = Candidate("resume", 240, PlanTaskKind.Resume);
        var due = Candidate("due", 30, PlanTaskKind.DueReview);
        var selected = DailyPlanner.Select(300, [resume, Candidate("unknown", null), Candidate("large", 90),
            due, Candidate("resume", 20), Candidate("fit", 30)], [], Now);
        Assert.Equal(new[] { "resume", "due", "fit" }, selected.Tasks.Select(t => t.Target.Scope));
        Assert.Equal(new[] { "missing_estimate", "budget" }, selected.Skipped.Select(t => t.Reason));
        Assert.Equal(300, selected.Tasks.Sum(t => t.Target.Seconds));
    }

    [Fact]
    public void RegenerationPreservesStableIdsFactsAndBudget()
    {
        var resume = Candidate("resume", 120, PlanTaskKind.Resume);
        var review = Candidate("cycle1", 30, PlanTaskKind.DueReview);
        var lesson = Candidate("lesson", 60);
        var first = DailyPlanner.Select(300, [resume, review, lesson], [], Now);
        var fact = Guid.NewGuid();
        var prior = first.Tasks.Select(t => t.Target.Scope switch
        {
            "resume" => t with { Status = "InProgress" },
            "cycle1" => t with { Status = "Completed", CompletionFactId = fact },
            _ => t with { Status = "Unavailable", Reason = "resource_unavailable" }
        }).ToArray();
        var cycle2 = Candidate("cycle2", 30, PlanTaskKind.DueReview);
        var second = DailyPlanner.Select(300, [resume, review, cycle2], prior, Now.AddMinutes(1));
        Assert.Equal(prior[0].Id, second.Tasks[0].Id);
        Assert.Equal(prior[1].Id, second.Tasks[1].Id);
        Assert.Equal(fact, second.Tasks[1].CompletionFactId);
        Assert.Equal(prior[2].Id, second.Tasks.Single(t => t.Status == "Unavailable").Id);
        Assert.Equal(180, second.Tasks.Where(t => t.Status != "Unavailable").Sum(t => t.Target.Seconds));
        var restored = DailyPlanner.Select(300, [resume, review, cycle2, lesson], second.Tasks, Now.AddMinutes(2));
        Assert.Single(restored.Tasks.Where(t => t.Target.Scope == "lesson"));
        Assert.Equal(prior[2].Id, restored.Tasks.Single(t => t.Target.Scope == "lesson").Id);
    }
}
