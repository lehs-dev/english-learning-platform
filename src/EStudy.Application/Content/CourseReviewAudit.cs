namespace EStudy.Application.Content;

public enum CourseReviewAction { Approve, Return, Publish, Archive }

public sealed record CourseReviewAudit(Guid ActorId, CourseReviewAction Action, Guid VersionId, Guid? ReviewRequestId,
    Guid ExpectedRevision, Guid Revision, DateTimeOffset OccurredAt, Guid? PublicationId = null,
    Guid? PreviousPublicationId = null, Guid? PreviousVersionId = null);

public interface ICourseReviewAuditWriter
{
    void Add(CourseReviewAudit audit);
}
