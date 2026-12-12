namespace EStudy.Application.Engagement;

public sealed record DailyPlanInput(
    Guid ExpectedAccountId,
    DateOnly ExpectedDate,
    Guid RequestId,
    Guid? ExpectedRevision
);
