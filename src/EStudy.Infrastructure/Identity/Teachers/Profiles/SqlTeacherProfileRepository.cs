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

internal sealed class SqlTeacherProfileRepository(StudyDbContext db)
    : ITeacherProfileRepository
{
    public Task<TeacherPublicProfile?> FindOwnAsync(
        Guid teacherId,
        bool forUpdate,
        CancellationToken ct
    ) =>
        Query(forUpdate)
            .SingleOrDefaultAsync(
                profile => profile.TeacherId == teacherId,
                ct
            );

    public Task<TeacherPublicProfile> LoadAsync(
        Guid profileId,
        bool forUpdate,
        CancellationToken ct
    ) => Query(forUpdate).SingleAsync(profile => profile.Id == profileId, ct);

    public void Add(TeacherPublicProfile profile) =>
        db.Set<TeacherPublicProfile>().Add(profile);

    public void AddDecisionSnapshot(
        TeacherPublicProfile profile,
        TeacherProfileSnapshot snapshot,
        Guid expectedRevision
    )
    {
        db.Set<TeacherProfileSnapshot>().Add(snapshot);
        db.ChangeTracker.DetectChanges();
        if (
            db.Entry(profile).State != EntityState.Modified
            || db.Entry(profile).Property(row => row.Revision).OriginalValue
                != expectedRevision
        )
            throw new InvalidOperationException(
                "Profile decision requires a tracked aggregate transition."
            );
    }

    private IQueryable<TeacherPublicProfile> Query(bool forUpdate) =>
        forUpdate
            ? db.Set<TeacherPublicProfile>().AsTracking()
            : db.Set<TeacherPublicProfile>().AsNoTracking();
}
