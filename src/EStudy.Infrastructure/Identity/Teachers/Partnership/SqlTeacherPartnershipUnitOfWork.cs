using EStudy.Application.Common;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class SqlTeacherPartnershipUnitOfWork(StudyDbContext db)
    : ITeacherPartnershipUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AcquireApplicationAsync(Guid learnerId, CancellationToken ct) =>
        TeacherApplicationStore.AcquireAsync(db, learnerId, ct);

    public Task AdvanceAuthorizationAsync(Guid userId, CancellationToken ct) =>
        AuthorizationEpochs.AdvanceAsync(db, [userId], ct);

    public void AddNotice(
        Guid learnerId,
        Guid applicationId,
        string kind,
        DateTimeOffset now
    ) =>
        db.Set<TeacherPartnershipNotice>()
            .Add(new(learnerId, applicationId, kind, now));

    public void AddAudit(GovernanceMutationAudit entry) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    entry.ActorId,
                    entry.Action,
                    entry.TargetType,
                    entry.TargetId,
                    entry.At,
                    entry.CorrelationId,
                    entry.Details
                )
            );

    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw TeacherPartnershipErrors.Conflict();
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw TeacherPartnershipErrors.Conflict();
        }
    }
}
