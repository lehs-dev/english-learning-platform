using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherCourseScopeUnitOfWork(
    StudyDbContext db,
    CoursePublicationStore publications
) : ITeacherCourseScopeUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AcquireExclusivePublicationAsync(
        Guid courseId,
        CancellationToken ct
    ) => publications.AcquireAsync(courseId, PublicationLock.Exclusive, ct);

    public Task AdvanceAuthorizationEpochAsync(
        Guid teacherId,
        CancellationToken ct
    ) => AuthorizationEpochs.AdvanceAsync(db, [teacherId], ct);

    public void AddAudit(TeacherCourseScopeAudit audit) =>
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

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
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
