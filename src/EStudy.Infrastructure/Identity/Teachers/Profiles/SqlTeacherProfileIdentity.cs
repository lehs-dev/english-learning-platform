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

internal sealed class SqlTeacherProfileIdentity(
    StudyDbContext db,
    TeacherProfileSql visibility,
    MfaSessionContext session,
    ApplicationRuntimeOptions runtime
) : ITeacherProfileIdentity
{
    public bool LocalDemoEnabled => runtime.LocalDemoEnabled;

    public Task<MfaSessionIdentity?> ReadSessionAsync() => session.ReadAsync();

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) => visibility.EligibleTeachers.ContainsAsync(teacherId, ct);

    public Task<bool> IsCurrentSessionAsync(
        Guid userId,
        string stamp,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        db.Users.AnyAsync(
            user =>
                user.Id == userId
                && user.SecurityStamp == stamp
                && (
                    !user.LockoutEnabled
                    || user.LockoutEnd == null
                    || user.LockoutEnd <= now
                ),
            ct
        );

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => AuthorizationEpochs.ReadAsync(db, userId, ct);
}
