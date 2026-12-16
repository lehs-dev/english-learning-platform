namespace EStudy.Application.Analytics.Administration;

public sealed record AdminAuditEntry(
    Guid Id,
    Guid? ActorId,
    Guid? TargetId,
    string TargetType,
    string Action,
    DateTimeOffset OccurredAt,
    string Outcome,
    string? Details
);
