using EStudy.Application.Common;
using EStudy.Application.Identity.Accounts;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts;

internal sealed class SqlAccountUnitOfWork(StudyDbContext db)
    : IAccountUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AdvanceAuthorizationAsync(
        Guid accountId,
        CancellationToken ct
    ) => AuthorizationEpochs.AdvanceAsync(db, [accountId], ct);

    public void AddAudit(AccountAuditEntry entry) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    entry.ActorId,
                    entry.Action,
                    "Account",
                    entry.AccountId,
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
        catch (DbUpdateException error)
            when (IdentityWriteErrors.IsDuplicateIdentity(error))
        {
            throw new DuplicateAccountIdentityException(error);
        }
    }

    public void ResetAfterFailedWrite() => db.ChangeTracker.Clear();
}
