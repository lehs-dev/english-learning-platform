using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CoursePublicationStore(StudyDbContext db)
    : ICoursePublications
{
    public Task<Guid?> FindCourseIdAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db
            .CourseVersions.Where(version => version.Id == versionId)
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(ct);

    public Task<ActivePublication?> FindActiveAsync(
        Guid courseId,
        CancellationToken ct
    ) =>
        (
            from window in db.Set<PublicationWindow>()
            join version in db.CourseVersions
                on window.CourseVersionId equals version.Id
            where window.CourseId == courseId && window.EndedAt == null
            select new ActivePublication(
                window,
                version.Number,
                db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
            )
        ).SingleOrDefaultAsync(ct);

    public Task<int?> FindLatestArchivedNumberAsync(
        Guid courseId,
        CancellationToken ct
    ) =>
        db
            .CourseVersions.Where(version =>
                version.CourseId == courseId && version.ArchivedAt != null
            )
            .MaxAsync(version => (int?)version.Number, ct);

    public void Add(PublicationWindow window) =>
        db.Set<PublicationWindow>().Add(window);

    public async Task<T> InTransactionAsync<T>(
        Guid courseId,
        PublicationLock mode,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        // Privileged content already owns the outer governance transaction.
        if (db.Database.CurrentTransaction is not null)
        {
            await GovernanceSecurityTransaction.RequireHeldAsync(db, ct);
            await AcquireAsync(courseId, mode, ct);
            return await operation();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(
            ct
        );
        await AcquireAsync(courseId, mode, ct);
        var result = await operation();
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task AcquireAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    )
    {
        var resource = "EStudy:Publication:" + courseId.ToString("D");
        var lockMode = mode switch
        {
            PublicationLock.Shared => "Shared",
            PublicationLock.Exclusive => "Exclusive",
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = {lockMode},
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51062, 'Could not lock the course publication.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51062)
        {
            throw new UseCaseException(
                409,
                "content.publication_busy",
                "Course publication is busy. Refresh and retry."
            );
        }
    }
}
