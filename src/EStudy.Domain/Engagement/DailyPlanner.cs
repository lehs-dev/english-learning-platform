namespace EStudy.Domain.Engagement;

public static class DailyPlanner
{
    public const string Version = "planner/1";

    // Sources arrive in policy order, with stable tie-breaks applied by the projection.
    // Historical unavailable tasks never consume budget; completed/in-progress tasks do.
    public static PlanSelection Select(
        int budgetSeconds,
        IEnumerable<PlanCandidate> candidates,
        IEnumerable<PlanTask> previous,
        DateTimeOffset now
    )
    {
        var selection = new PlanSelectionBuilder(budgetSeconds, previous, now);
        foreach (var candidate in candidates)
            selection.Consider(candidate);
        return selection.Finish();
    }
}
