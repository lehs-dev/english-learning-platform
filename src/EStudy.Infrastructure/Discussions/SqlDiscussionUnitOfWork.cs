using EStudy.Application.Common;
using EStudy.Application.Discussions;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Discussions;

internal sealed class SqlDiscussionUnitOfWork(StudyDbContext db)
    : IDiscussionUnitOfWork
{
    public async Task<IApplicationTransaction> BeginModerationAsync(
        CancellationToken cancellationToken
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(
                db,
                cancellationToken
            )
        );

    public void AddAudit(DiscussionAuditEntry entry) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    entry.ActorId,
                    entry.Action,
                    entry.TargetType,
                    entry.TargetId,
                    entry.OccurredAt,
                    entry.CorrelationId,
                    entry.Details
                )
            );

    public async Task SaveNewAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new DuplicateDiscussionWriteException(error);
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw DiscussionErrors.Conflict();
        }
    }

    public void ResetAfterFailedWrite() => db.ChangeTracker.Clear();
}
