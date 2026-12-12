using System.Text.Json;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Infrastructure.SelfStudy.Catalog.EmbeddedStudyCatalog;

namespace EStudy.Infrastructure.SelfStudy.Persistence;

internal static class StudySessionStorage
{
    internal static string Encode<T>(T data) =>
        JsonSerializer.Serialize(
            data is SelfStudySession session
                ? session.Capture()
                : (object?)data,
            Json
        );

    internal static T Decode<T>(string data) =>
        typeof(T) == typeof(SelfStudySession)
            ? (T)
                (object)
                    SelfStudySession.Restore(
                        JsonSerializer.Deserialize<SelfStudySessionSnapshot>(
                            data,
                            Json
                        )!
                    )
            : JsonSerializer.Deserialize<T>(data, Json)!;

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
