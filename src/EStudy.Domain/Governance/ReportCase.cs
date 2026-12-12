using EStudy.Domain.Common;

namespace EStudy.Domain.Governance;

public sealed class ReportCase
{
    private ReportCase() { }

    public ReportCase(
        Guid id,
        Guid reporterId,
        Guid courseId,
        Guid versionId,
        Guid? relationshipId,
        Guid requestKey,
        string fingerprint,
        string reason,
        DateTimeOffset now
    )
    {
        if (
            new[] { id, reporterId, courseId, versionId, requestKey }.Contains(
                Guid.Empty
            )
            || relationshipId == Guid.Empty
            || fingerprint.Length != 64
            || reason.Trim().Length is < 1 or > 2000
        )
            throw new DomainException(
                "reports.invalid_request",
                "Invalid report target or reason."
            );
        Id = id;
        ReporterId = reporterId;
        CourseId = courseId;
        TargetVersionId = versionId;
        RelationshipId = relationshipId;
        Kind = relationshipId.HasValue
            ? ReportTargetKind.GuidedRelationship
            : ReportTargetKind.Course;
        RequestKey = requestKey;
        PayloadHash = fingerprint;
        Reason = reason.Trim();
        CreatedAt = now.ToUniversalTime();
        Revision = id;
    }

    public Guid Id { get; private set; }
    public Guid ReporterId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid TargetVersionId { get; private set; }
    public Guid? RelationshipId { get; private set; }
    public ReportTargetKind Kind { get; private set; }
    public Guid RequestKey { get; private set; }
    public string PayloadHash { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public ModerationStage Stage { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public string? DecisionReason { get; private set; }
    public string? Outcome { get; private set; }
    public DateTimeOffset? InvestigatedAt { get; private set; }

    public void Apply(
        ModerationDecision decision,
        Guid actorId,
        Guid nextRevision,
        DateTimeOffset now
    )
    {
        if (
            actorId == Guid.Empty
            || nextRevision == Guid.Empty
            || nextRevision == Revision
            || now < CreatedAt
        )
            throw new DomainException(
                "reports.invalid_decision",
                "Invalid actor, revision or time."
            );
        var next = decision.NextStage(Stage, Revision);
        if (decision.Action != ModerationAction.Assign && AssigneeId != actorId)
            throw new DomainException(
                "reports.not_assignee",
                "Only the assigned moderator may investigate or finish this case."
            );
        if (decision.Action == ModerationAction.Assign)
        {
            AssigneeId = decision.AssigneeId;
            InvestigatedAt = null;
        }
        if (decision.Action == ModerationAction.Investigate)
            InvestigatedAt = now.ToUniversalTime();
        if (next is ModerationStage.Resolved or ModerationStage.Dismissed)
        {
            ResolvedAt = now.ToUniversalTime();
            Outcome = decision.Outcome;
            DecisionReason = decision.Reason;
        }
        Stage = next;
        Revision = nextRevision;
    }
}
