using EStudy.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class ScoringPolicyLock
{
    internal static async Task AcquireAsync(
        StudyDbContext db,
        bool exclusive,
        CancellationToken ct
    )
    {
        var mode = exclusive ? "Exclusive" : "Shared";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'EStudy:ScoringPolicy:Global', @LockMode = {mode},
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51076, 'Could not lock the scoring policy.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51076)
        {
            throw new UseCaseException(
                409,
                "policy.busy",
                "Scoring policy is busy. Retry."
            );
        }
    }
}
