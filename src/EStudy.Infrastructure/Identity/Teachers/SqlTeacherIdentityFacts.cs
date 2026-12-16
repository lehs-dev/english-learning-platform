using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlTeacherIdentityFacts(
    StudyDbContext db,
    MfaSessionContext session
) : ITeacherCourseScopeIdentity
{
    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        session.ReadAsync();

    public Task<bool> HasCurrentSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    ) =>
        db.Users.AnyAsync(
            user => user.Id == userId && user.SecurityStamp == stamp,
            ct
        );

    public Task<bool> IsLinkedTeacherAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        db.Set<TeacherAccountLink>()
            .AnyAsync(
                link =>
                    link.LearnerId == learnerId && link.TeacherId == teacherId,
                ct
            );

    public Task<bool> HasTeacherAccountLinkAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        db.Set<TeacherAccountLink>()
            .AnyAsync(link => link.TeacherId == teacherId, ct);

    public Task<IReadOnlySet<string>> ReadPermissionsAsync(
        Guid teacherId,
        CancellationToken ct
    ) => CurrentIdentityGrants.ReadGovernanceAsync(db, teacherId, ct);

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    ) =>
        TeacherAccessQuery
            .EligibleTeachers(db, permission)
            .ContainsAsync(teacherId, ct);
}
