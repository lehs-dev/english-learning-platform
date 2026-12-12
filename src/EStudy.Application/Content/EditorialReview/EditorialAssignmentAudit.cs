namespace EStudy.Application.Content.EditorialReview;

public sealed record EditorialAssignmentAudit(
    Guid ActorId,
    Guid VersionId,
    DateTimeOffset OccurredAt,
    Guid Revision,
    string Reason,
    Guid ReviewRequestId,
    Guid? PreviousReviewerId,
    Guid ReviewerId
);
