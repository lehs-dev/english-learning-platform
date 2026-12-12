using EStudy.Application.Content;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EditorialReviewAuditWriter(StudyDbContext db)
    : IEditorialReviewAuditWriter
{
    public void Add(EditorialReviewAudit audit) =>
        db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(audit));
}
