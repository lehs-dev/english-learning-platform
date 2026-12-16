using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Profiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlTeacherProfileUnitOfWork(StudyDbContext db)
    : ITeacherProfileUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public void AddAudit(
        Guid actorId,
        string action,
        TeacherPublicProfile profile,
        DateTimeOffset at
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    action,
                    "TeacherPublicProfile",
                    profile.Id,
                    at,
                    profile.Revision,
                    new
                    {
                        revision = profile.Revision,
                        status = profile.Status.ToString(),
                    }
                )
            );

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }
}
