namespace EStudy.Domain.Content;

public sealed class EditorialReviewSubmission
{
    private EditorialReviewSubmission() { }

    internal EditorialReviewSubmission(
        Guid reviewRequestId,
        Guid actorId,
        DateTimeOffset occurredAt,
        Guid revision
    )
    {
        ReviewRequestId = reviewRequestId;
        ActorId = actorId;
        OccurredAt = occurredAt;
        Revision = revision;
    }

    public Guid ReviewRequestId { get; private set; }
    public Guid ActorId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid Revision { get; private set; }
}
