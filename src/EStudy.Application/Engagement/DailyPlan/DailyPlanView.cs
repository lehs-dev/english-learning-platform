namespace EStudy.Application.Engagement;

public sealed record DailyPlanView(
    Guid AccountId,
    DateOnly Date,
    DailyPlanDetail? Plan
);
