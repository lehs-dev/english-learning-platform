using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Mutations;

internal sealed class SqlGovernanceMutationUnitOfWork(
    StudyDbContext db,
    IStudyDayTransactions studyDays
) : IGovernanceMutationUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        if (db.ChangeTracker.HasChanges())
            throw new InvalidOperationException(
                "Governance requires a clean unit of work."
            );
        db.ChangeTracker.Clear();
        return new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );
    }

    public Task RequireHeldAsync(CancellationToken ct) =>
        GovernanceSecurityTransaction.RequireHeldAsync(db, ct);

    public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct) =>
        studyDays.AcquireAsync(learnerId, ct);

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => AuthorizationEpochs.ReadAsync(db, userId, ct);

    public Task AdvanceAuthorizationAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken ct
    ) => AuthorizationEpochs.AdvanceAsync(db, userIds, ct);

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

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw GovernanceMutationErrors.Conflict(
                "identity.governance_conflict",
                "Security state changed. Refresh and retry."
            );
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw GovernanceMutationErrors.Conflict(
                "identity.governance_conflict",
                "Security state conflicts with an existing record."
            );
        }
    }
}
