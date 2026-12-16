namespace EStudy.Application.Discussions;

public sealed record DiscussionAuditEntry(
    Guid ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    DateTimeOffset OccurredAt,
    Guid CorrelationId,
    IReadOnlyDictionary<string, object?> Details
);
