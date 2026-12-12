namespace EStudy.Application.Analytics;

public sealed record TeacherAnalyticsAudit(
    Guid ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    DateTimeOffset OccurredAt,
    Guid CorrelationId,
    object SafeDetails
);
