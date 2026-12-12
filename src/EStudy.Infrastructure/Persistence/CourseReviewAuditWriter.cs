using EStudy.Application.Content;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseReviewAuditWriter(StudyDbContext db)
    : ICourseReviewAuditWriter
{
    public void Add(CourseReviewAudit audit) =>
        db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(audit));
}
