using EStudy.Application.Analytics;
using EStudy.Application.Content;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherAnalyticsUnitOfWork(
    StudyDbContext db,
    CoursePublicationStore publications
) : ITeacherAnalyticsUnitOfWork
{
    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    ) => publications.AcquireAsync(courseId, mode, ct);

    public void AddAudit(TeacherAnalyticsAudit audit) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    audit.ActorId,
                    audit.Action,
                    audit.TargetType,
                    audit.TargetId,
                    audit.OccurredAt,
                    audit.CorrelationId,
                    audit.SafeDetails
                )
            );

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
