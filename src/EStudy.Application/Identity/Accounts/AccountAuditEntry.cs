namespace EStudy.Application.Identity.Accounts;

public sealed record AccountAuditEntry(
    Guid ActorId,
    string Action,
    Guid AccountId,
    DateTimeOffset At,
    Guid CorrelationId,
    IReadOnlyDictionary<string, object?> Details
);
