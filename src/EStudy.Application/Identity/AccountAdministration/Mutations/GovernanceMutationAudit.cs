namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public sealed record GovernanceMutationAudit(
    Guid ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    DateTimeOffset At,
    Guid CorrelationId,
    IReadOnlyDictionary<string, object?> Details
);
