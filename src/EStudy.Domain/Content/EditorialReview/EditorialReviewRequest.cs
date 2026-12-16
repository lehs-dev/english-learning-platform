using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// The round belongs to the version aggregate. Submission evidence is never
// rewritten by decisions; the immutable audit fact is persisted in the same save.
public sealed class EditorialReviewRequest
{
    private EditorialReviewRequest() { }

    internal EditorialReviewRequest(
        Guid id,
        Guid courseVersionId,
        int round,
        Guid submittedBy,
        DateTimeOffset submittedAt,
        Guid revision
    )
    {
        if (
            id == Guid.Empty
            || courseVersionId == Guid.Empty
            || submittedBy == Guid.Empty
            || revision == Guid.Empty
            || round < 1
        )
            throw new DomainException(
                "content.invalid_id",
                "Review identifiers and round are required."
            );
        Id = id;
        CourseVersionId = courseVersionId;
        Round = round;
        SubmittedBy = submittedBy;
        SubmittedAt = submittedAt;
        SubmittedRevision = revision;
        Revision = revision;
        Status = EditorialReviewStatus.Open;
        SubmissionAudit = new EditorialReviewSubmission(
            id,
            submittedBy,
            submittedAt,
            revision
        );
    }

    public Guid Id { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public int Round { get; private set; }
    public EditorialReviewStatus Status { get; private set; }
    public Guid SubmittedBy { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public Guid SubmittedRevision { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? Reason { get; private set; }
    public Guid Revision { get; private set; }
    public Guid? AssignedReviewerId { get; private set; }
    public Guid? AssignmentRevision { get; private set; }
    public EditorialReviewSubmission SubmissionAudit { get; private set; } =
        null!;

    internal void Decide(
        Guid reviewer,
        string? reason,
        Guid revision,
        DateTimeOffset now
    )
    {
        if (Status != EditorialReviewStatus.Open)
            throw new DomainException(
                "content.invalid_transition",
                "Review request is closed."
            );
        if (AssignedReviewerId.HasValue && AssignedReviewerId != reviewer)
            throw new DomainException(
                "content.reviewer_assigned",
                "This round has an assigned reviewer."
            );
        Status = reason is null
            ? EditorialReviewStatus.Approved
            : EditorialReviewStatus.Returned;
        DecidedBy = reviewer;
        DecidedAt = now;
        Reason = reason;
        Revision = revision;
    }

    public void Assign(Guid reviewer, Guid? expected, Guid next)
    {
        if (
            Status != EditorialReviewStatus.Open
            || expected != AssignmentRevision
            || reviewer == Guid.Empty
            || next == Guid.Empty
        )
            throw new DomainException(
                "content.stale_revision",
                "Refresh the review assignment."
            );
        AssignedReviewerId = reviewer;
        AssignmentRevision = next;
    }
}
