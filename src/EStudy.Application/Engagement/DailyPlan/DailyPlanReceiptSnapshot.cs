namespace EStudy.Application.Engagement;

public sealed record DailyPlanReceiptSnapshot(
    Guid PlanId,
    DateOnly Date,
    Guid? ExpectedRevision
);
