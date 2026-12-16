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

internal sealed class TeacherProfileSql(
    StudyDbContext db,
    ApplicationRuntimeOptions runtime
)
{
    internal IQueryable<Guid> EligibleTeachers =>
        TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherProfile,
            runtime.LocalDemoEnabled
        );
    internal IQueryable<TeacherPublicProfile> Visible =>
        TeacherAccessQuery.VisibleProfiles(db, runtime.LocalDemoEnabled);

    internal IQueryable<TeacherProfileSnapshot> PublicSnapshots =>
        from profile in Visible
        join snapshot in db.Set<TeacherProfileSnapshot>().AsNoTracking()
            on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
        where
            snapshot.ProfileId == profile.Id
            && snapshot.Outcome == TeacherProfileStatus.Approved
        select snapshot;

    internal IQueryable<TeacherPublicProfile> Reviewable(Guid actorId) =>
        db.Set<TeacherPublicProfile>()
            .Where(p =>
                EligibleTeachers.Contains(p.TeacherId)
                && p.TeacherId != actorId
                && !db.Set<TeacherAccountLink>()
                    .Any(l =>
                        l.TeacherId == p.TeacherId && l.LearnerId == actorId
                    )
            );
}
