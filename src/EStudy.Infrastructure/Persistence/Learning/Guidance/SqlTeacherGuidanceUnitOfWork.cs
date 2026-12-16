using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherGuidanceUnitOfWork(
    StudyDbContext db,
    IStudyDayTransactions studyDays,
    CoursePublicationStore publications
) : ITeacherGuidanceUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct) =>
        studyDays.AcquireAsync(learnerId, ct);

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    ) => publications.AcquireAsync(courseId, mode, ct);

    public void AddAudit(
        Guid? actorId,
        string action,
        string targetType,
        Guid targetId,
        Guid revision,
        object details,
        DateTimeOffset now
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    action,
                    targetType,
                    targetId,
                    now,
                    revision,
                    details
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
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }
}
