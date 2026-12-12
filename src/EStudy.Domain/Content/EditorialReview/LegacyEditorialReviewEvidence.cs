namespace EStudy.Domain.Content;

// A read-only snapshot of the evidence present before review rounds existed.
// No inferred submitter, submit time, decision time or historical round number.
public sealed class LegacyEditorialReviewEvidence
{
    private LegacyEditorialReviewEvidence() { }

    public Guid CourseVersionId { get; private set; }
    public Guid AuthorId { get; private set; }
    public PublicationStatus Status { get; private set; }
    public Guid? ReviewerId { get; private set; }
    public string? ReviewNote { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public Guid Revision { get; private set; }
}
