using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record DailyPlanLaunch(
    Guid AccountId,
    Guid PlanId,
    Guid TaskId,
    PlanCandidate Target,
    Guid? OpenSessionId,
    string? Meaning
);
