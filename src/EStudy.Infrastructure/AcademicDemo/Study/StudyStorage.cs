using System.Text.Json;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

internal static class StudyStorage
{
    internal static string Encode<T>(T data) =>
        JsonSerializer.Serialize(data, Json);

    internal static T Decode<T>(string data) =>
        JsonSerializer.Deserialize<T>(data, Json)!;

    // All mutations for a learner take the same transaction-scoped SQL lock.
    internal static async Task<IDbContextTransaction> BeginLearnerUpdateAsync(
        this StudyDbContext db,
        Guid learner,
        CancellationToken ct
    )
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var key = $"EStudy:AcademicLearner:{learner:D}";
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 8000;
                IF @result < 0 THROW 51069, 'Academic learner lock unavailable.', 1;
                """,
                ct
            );
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
