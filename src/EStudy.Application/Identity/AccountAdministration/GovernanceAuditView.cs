namespace EStudy.Application.Identity;

public sealed record GovernanceAuditView(
    Guid Id,
    string Action,
    string TargetType,
    Guid? TargetId,
    Guid? ActorId,
    DateTimeOffset OccurredAt,
    string Outcome
);
