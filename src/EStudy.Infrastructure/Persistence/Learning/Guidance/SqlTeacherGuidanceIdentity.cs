using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherGuidanceIdentity(
    StudyDbContext db,
    MfaSessionContext session
) : ITeacherGuidanceIdentity
{
    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        session.ReadAsync();

    public Task<bool> MatchesSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    ) =>
        db.Users.AnyAsync(
            user => user.Id == userId && user.SecurityStamp == stamp,
            ct
        );

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    ) =>
        TeacherAccessQuery
            .EligibleTeachers(db, permission)
            .ContainsAsync(teacherId, ct);

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => AuthorizationEpochs.ReadAsync(db, userId, ct);
}
