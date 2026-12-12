using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherApplicationStore(StudyDbContext db)
    : ITeacherApplicationStore
{
    private DbSet<TeacherApplication> Applications =>
        db.Set<TeacherApplication>();

    public Task<bool> IsActiveLearnerAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db
            .AccountStates.AsNoTracking()
            .AnyAsync(
                s =>
                    s.UserId == learnerId
                    && s.AccountKind == "Learner"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended,
                ct
            );

    public Task<TeacherApplication?> LatestAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        Applications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                a =>
                    a.ApplicantLearnerId == learnerId
                    && !Applications.Any(next =>
                        next.PreviousApplicationId == a.Id
                    ),
                ct
            );

    public Task<TeacherApplication?> FindOwnedAsync(
        Guid learnerId,
        Guid id,
        CancellationToken ct
    ) =>
        Applications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                a => a.ApplicantLearnerId == learnerId && a.Id == id,
                ct
            );

    public async Task<T> InLearnerTransactionAsync<T>(
        Guid learnerId,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        try
        {
            await AcquireAsync(db, learnerId, ct);
            var result = await operation(ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (SqlException ex) when (ex.Number == 51081)
        {
            throw new UseCaseException(
                409,
                "teacher_application.busy",
                "Application is busy. Reload and retry."
            );
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql
                && (
                    sql.Message.Contains(
                        "TeacherApplications",
                        StringComparison.Ordinal
                    )
                )
            )
        {
            throw new UseCaseException(
                409,
                "teacher_application.state_changed",
                "Reload the current application before submitting."
            );
        }
    }

    internal static async Task AcquireAsync(
        StudyDbContext db,
        Guid learnerId,
        CancellationToken ct
    )
    {
        await GovernanceSecurityTransaction.RequireHeldAsync(db, ct);
        var resource = $"EStudy:TeacherApplication:{learnerId:D}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51081, 'Could not lock teacher application.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51081)
        {
            throw new UseCaseException(
                409,
                "teacher_application.busy",
                "Application is busy. Reload and retry."
            );
        }
    }

    public void Add(TeacherApplication application)
    {
        Applications.Add(application);
        db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(application));
    }

    private IQueryable<TeacherApplication> ReviewScope(Guid reviewerId) =>
        Applications
            .AsNoTracking()
            .Where(a =>
                a.Status == TeacherApplicationStatus.Pending
                && a.ApplicantLearnerId != reviewerId
                && !db.Set<TeacherAccountLink>()
                    .Any(link =>
                        link.TeacherId == reviewerId
                        && link.LearnerId == a.ApplicantLearnerId
                    )
                && db.AccountStates.Any(s =>
                    s.UserId == a.ApplicantLearnerId
                    && s.AccountKind == "Learner"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended
                )
            );

    public async Task<TeacherApplicationQueuePage> QueueAsync(
        Guid reviewerId,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var rows = await ReviewScope(reviewerId)
            .OrderBy(a => a.SubmittedAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(a => new TeacherApplicationQueueItem(a.Id, a.SubmittedAt))
            .ToListAsync(ct);
        return new(
            reviewerId,
            page,
            rows.Count > pageSize,
            rows.Take(pageSize).ToArray()
        );
    }

    public Task<TeacherApplication?> PendingForReviewAsync(
        Guid reviewerId,
        Guid id,
        CancellationToken ct
    ) => ReviewScope(reviewerId).SingleOrDefaultAsync(a => a.Id == id, ct);
}
