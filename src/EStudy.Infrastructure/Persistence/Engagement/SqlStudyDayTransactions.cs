using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlStudyDayTransactions(StudyDbContext db)
    : IStudyDayTransactions
{
    public bool HasTransaction => db.Database.CurrentTransaction is not null;

    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await db.Database.BeginTransactionAsync(ct)
        );

    public async Task<IApplicationTransaction> BeginSharedGovernanceAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct, shared: true)
        );

    // For a transaction that already owns the governance lock. Never acquire
    // governance after this lock or a course-publication lock.
    public async Task AcquireAsync(Guid learnerId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Learner lock requires an existing transaction."
            );
        // All engagement writers and timezone/goal edits synchronize per Learner.
        // The lock also protects first XP eligibility across logical lesson versions.
        var resource = $"EStudy:StudyDay:{learnerId:D}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51071, 'Could not lock learner study activity.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51071)
        {
            throw new UseCaseException(
                409,
                "engagement.source_busy",
                "Study activity is busy. Refresh and retry."
            );
        }
    }
}
