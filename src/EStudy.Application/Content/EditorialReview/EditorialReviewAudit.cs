namespace EStudy.Application.Content;

public sealed record EditorialReviewAudit(
    Guid ActorId,
    EditorialReviewAction Action,
    Guid VersionId,
    Guid? ReviewRequestId,
    Guid ExpectedRevision,
    Guid Revision,
    DateTimeOffset OccurredAt,
    Guid? PublicationId = null,
    Guid? PreviousPublicationId = null,
    Guid? PreviousVersionId = null
);
