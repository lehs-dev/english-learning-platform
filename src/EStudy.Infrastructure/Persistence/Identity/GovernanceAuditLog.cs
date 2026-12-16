using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Persistence;

internal sealed class GovernanceAuditLog
{
    private GovernanceAuditLog() { }

    internal GovernanceAuditLog(EditorialReviewAudit audit)
    {
        Id = Guid.NewGuid();
        ActorId = audit.ActorId;
        Action = audit.Action switch
        {
            EditorialReviewAction.Approve => "content.review.approve",
            EditorialReviewAction.Return => "content.review.return",
            EditorialReviewAction.Publish => "content.publish",
            EditorialReviewAction.Archive => "content.archive",
            _ => throw new ArgumentOutOfRangeException(nameof(audit)),
        };
        TargetType = "CourseVersion";
        TargetId = audit.VersionId;
        Outcome = "Succeeded";
        OccurredAt = audit.OccurredAt;
        CorrelationId = audit.Revision.ToString("D");
        SafeDetails = audit.Action
            is EditorialReviewAction.Publish
                or EditorialReviewAction.Archive
            ? JsonSerializer.Serialize(
                new
                {
                    reviewRequestId = audit.ReviewRequestId,
                    expectedRevision = audit.ExpectedRevision,
                    revision = audit.Revision,
                    publicationId = audit.PublicationId,
                    previousPublicationId = audit.PreviousPublicationId,
                    previousVersionId = audit.PreviousVersionId,
                }
            )
            : JsonSerializer.Serialize(
                new
                {
                    reviewRequestId = audit.ReviewRequestId,
                    expectedRevision = audit.ExpectedRevision,
                    revision = audit.Revision,
                }
            );
    }

    internal GovernanceAuditLog(CourseVersionAccessBlock block)
    {
        Id = Guid.NewGuid();
        ActorId = block.ActorId;
        Action = "content.unpublish";
        TargetType = "CourseVersion";
        TargetId = block.CourseVersionId;
        Outcome = "Succeeded";
        OccurredAt = block.BlockedAt;
        CorrelationId = block.Id.ToString("D");
        SafeDetails = JsonSerializer.Serialize(
            new
            {
                blockId = block.Id,
                expectedRevision = block.VersionRevision,
                classification = block.Kind.ToString(),
                reason = block.Reason,
                hiddenBefore = false,
                hiddenAfter = true,
            }
        );
    }

    internal GovernanceAuditLog(
        EStudy.Domain.Identity.TeacherApplication application
    )
    {
        Id = Guid.NewGuid();
        ActorId = application.ApplicantLearnerId;
        Action = application.PreviousApplicationId is null
            ? "teachers.application.submit"
            : "teachers.application.reapply";
        TargetType = "TeacherApplication";
        TargetId = application.Id;
        Outcome = "Succeeded";
        OccurredAt = application.SubmittedAt;
        CorrelationId = application.Id.ToString("D");
        SafeDetails = JsonSerializer.Serialize(
            new { previousApplicationId = application.PreviousApplicationId }
        );
    }

    internal GovernanceAuditLog(XpLedgerEntry reversal)
    {
        if (reversal.Kind != EStudy.Domain.Engagement.XpGrantKind.Reversal)
            throw new ArgumentException("Reversal required.", nameof(reversal));
        Id = Guid.NewGuid();
        ActorId = reversal.ModeratedBy;
        Action = "engagement.xp.reverse";
        TargetType = "XpGrant";
        TargetId = reversal.OriginalGrantId;
        Outcome = "Succeeded";
        OccurredAt = reversal.RecordedAt!.Value;
        CorrelationId = reversal.Id.ToString("D");
        SafeDetails = JsonSerializer.Serialize(
            new { reversalId = reversal.Id }
        );
    }

    internal GovernanceAuditLog(LeaderboardModerationEvent change)
    {
        Id = Guid.NewGuid();
        ActorId = change.ActorId;
        Action = change.Excluded
            ? "engagement.leaderboard.exclude"
            : "engagement.leaderboard.reinstate";
        TargetType = "Learner";
        TargetId = change.LearnerId;
        Outcome = "Succeeded";
        OccurredAt = change.OccurredAt;
        CorrelationId = change.Id.ToString("D");
        SafeDetails = JsonSerializer.Serialize(
            new
            {
                eventId = change.Id,
                previousEventId = change.PreviousEventId,
            }
        );
    }

    internal GovernanceAuditLog(
        Guid? actorId,
        string action,
        string targetType,
        Guid targetId,
        DateTimeOffset occurredAt,
        Guid correlationId,
        object safeDetails,
        string outcome = "Succeeded"
    )
    {
        Id = Guid.NewGuid();
        ActorId = actorId;
        Action = action;
        TargetType = targetType;
        TargetId = targetId;
        Outcome = outcome;
        OccurredAt = occurredAt;
        CorrelationId = correlationId.ToString("D");
        SafeDetails = JsonSerializer.Serialize(safeDetails);
    }

    public Guid Id { get; private set; }
    public Guid? ActorId { get; private set; }
    public string Action { get; private set; } = null!;
    public string TargetType { get; private set; } = null!;
    public Guid? TargetId { get; private set; }
    public string Outcome { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
    public string CorrelationId { get; private set; } = null!;
    public string? SafeDetails { get; private set; }
}
