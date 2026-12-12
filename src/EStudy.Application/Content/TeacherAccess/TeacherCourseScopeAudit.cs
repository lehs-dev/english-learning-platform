namespace EStudy.Application.Content;

public sealed record TeacherCourseScopeAudit(
    Guid ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    DateTimeOffset OccurredAt,
    Guid CorrelationId,
    object SafeDetails
);
