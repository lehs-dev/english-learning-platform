using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public enum ReviewRequestStatus { Open, Returned, Approved }

// The round belongs to the version aggregate. Submission evidence is never
// rewritten by decisions; the immutable audit fact is persisted in the same save.
public sealed class ReviewRequest
{
    private ReviewRequest() { }

    internal ReviewRequest(Guid id, Guid courseVersionId, int round, Guid submittedBy, DateTimeOffset submittedAt, Guid revision)
    {
        if (id == Guid.Empty || courseVersionId == Guid.Empty || submittedBy == Guid.Empty || revision == Guid.Empty || round < 1)
            throw new DomainException("content.invalid_id", "Review identifiers and round are required.");
        Id = id;
        CourseVersionId = courseVersionId;
        Round = round;
        SubmittedBy = submittedBy;
        SubmittedAt = submittedAt;
        SubmittedRevision = revision;
        Revision = revision;
        Status = ReviewRequestStatus.Open;
        SubmissionAudit = new ReviewSubmissionAudit(id, submittedBy, submittedAt, revision);
    }

    public Guid Id { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public int Round { get; private set; }
    public ReviewRequestStatus Status { get; private set; }
    public Guid SubmittedBy { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public Guid SubmittedRevision { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? Reason { get; private set; }
    public Guid Revision { get; private set; }
    public Guid? AssignedReviewerId { get; private set; }
    public Guid? AssignmentRevision { get; private set; }
    public ReviewSubmissionAudit SubmissionAudit { get; private set; } = null!;

    internal void Decide(Guid reviewer, string? reason, Guid revision, DateTimeOffset now)
    {
        if (Status != ReviewRequestStatus.Open)
            throw new DomainException("content.invalid_transition", "Review request is closed.");
        if (AssignedReviewerId.HasValue && AssignedReviewerId != reviewer)
            throw new DomainException("content.reviewer_assigned", "This round has an assigned reviewer.");
        Status = reason is null ? ReviewRequestStatus.Approved : ReviewRequestStatus.Returned;
        DecidedBy = reviewer;
        DecidedAt = now;
        Reason = reason;
        Revision = revision;
    }

    public void Assign(Guid reviewer, Guid? expected, Guid next)
    {
        if (Status != ReviewRequestStatus.Open || expected != AssignmentRevision || reviewer == Guid.Empty || next == Guid.Empty)
            throw new DomainException("content.stale_revision", "Refresh the review assignment.");
        AssignedReviewerId = reviewer;
        AssignmentRevision = next;
    }
}

public sealed class ReviewSubmissionAudit
{
    private ReviewSubmissionAudit() { }

    internal ReviewSubmissionAudit(Guid reviewRequestId, Guid actorId, DateTimeOffset occurredAt, Guid revision)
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
