using EStudy.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EStudy.Infrastructure.Persistence;

// One SQL Server transaction-scoped security boundary. Acquire first:
// governance -> learner -> publication -> aggregate rows. Callers own commit.
// Never acquire governance from an authority adapter after resource locks.
internal static class GovernanceSecurityTransaction
{
    internal const string Resource = "EStudy:Governance:Security";

    internal static async Task<IDbContextTransaction> BeginAsync(
        StudyDbContext db,
        CancellationToken ct,
        bool shared = false
    )
    {
        if (db.Database.CurrentTransaction is not null)
            throw new InvalidOperationException(
                "Governance must start the outer transaction."
            );

        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var mode = shared ? "Shared" : "Exclusive";
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {Resource}, @LockMode = {mode},
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51075, 'Could not lock governance security.', 1;
                """,
                ct
            );
            return transaction;
        }
        catch (Exception ex)
        {
            await transaction.DisposeAsync();
            if (ex is SqlException { Number: 51075 })
                throw new UseCaseException(
                    409,
                    "identity.governance_busy",
                    "Security state is busy. Refresh and retry."
                );
            throw;
        }
    }

    internal static async Task RequireHeldAsync(
        StudyDbContext db,
        CancellationToken ct
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Governance transaction is required."
            );
        var mode = await db
            .Database.SqlQuery<string>(
                $"SELECT APPLOCK_MODE('public', {Resource}, 'Transaction') AS [Value]"
            )
            .SingleAsync(ct);
        if (mode != "Exclusive")
            throw new InvalidOperationException(
                "The exclusive governance lock must already be held."
            );
    }
}
