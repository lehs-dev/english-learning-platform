namespace EStudy.Application.Identity;

public sealed record AdminMfaAuditEntry(
    Guid UserId,
    string Action,
    DateTimeOffset OccurredAt,
    Guid CorrelationId,
    string Outcome,
    IReadOnlyDictionary<string, string> SafeDetails
);
