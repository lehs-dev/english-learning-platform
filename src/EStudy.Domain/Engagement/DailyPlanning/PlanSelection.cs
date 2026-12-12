namespace EStudy.Domain.Engagement;

public sealed record PlanSelection(
    IReadOnlyList<PlanTask> Tasks,
    IReadOnlyList<PlanSkip> Skipped
);
