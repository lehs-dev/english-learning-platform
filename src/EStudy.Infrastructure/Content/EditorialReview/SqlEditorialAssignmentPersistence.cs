using EStudy.Application.Content.EditorialReview;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Content.EditorialReview;

public sealed class SqlEditorialAssignmentPersistence(StudyDbContext db)
    : IEditorialAssignmentPersistence
{
    public async Task<bool> TryCommitAsync(
        EditorialAssignmentAudit audit,
        CancellationToken ct
    )
    {
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    audit.ActorId,
                    "content.review.assign",
                    "CourseVersion",
                    audit.VersionId,
                    audit.OccurredAt,
                    audit.Revision,
                    new
                    {
                        reason = audit.Reason,
                        reviewRequestId = audit.ReviewRequestId,
                        reviewerBefore = audit.PreviousReviewerId,
                        reviewerAfter = audit.ReviewerId,
                    }
                )
            );
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
