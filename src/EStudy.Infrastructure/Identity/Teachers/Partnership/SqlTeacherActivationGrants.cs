using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class SqlTeacherActivationGrants(StudyDbContext db)
    : ITeacherActivationGrants
{
    public async Task<TeacherActivationGrantSnapshot?> FindAsync(
        Guid grantId,
        CancellationToken ct
    ) =>
        Snapshot(
            await db.Set<TeacherActivationGrant>()
                .AsNoTracking()
                .SingleOrDefaultAsync(grant => grant.Id == grantId, ct)
        );

    public async Task<TeacherActivationGrantSnapshot?> FindForLearnerAsync(
        Guid grantId,
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        Snapshot(
            await db.Set<TeacherActivationGrant>()
                .SingleOrDefaultAsync(
                    grant =>
                        grant.Id == grantId
                        && grant.LearnerId == learnerId
                        && grant.TeacherId == teacherId,
                    ct
                )
        );

    public async Task<TeacherActivationGrantSnapshot?> CurrentForLearnerAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        Snapshot(
            await db.Set<TeacherActivationGrant>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    grant =>
                        grant.TeacherId == teacherId
                        && grant.LearnerId == learnerId
                        && grant.ConsumedAt == null
                        && grant.RevokedAt == null,
                    ct
                )
        );

    public async Task<TeacherActivationGrantSnapshot?> CurrentForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        Snapshot(
            await db.Set<TeacherActivationGrant>()
                .SingleOrDefaultAsync(
                    grant =>
                        grant.TeacherId == teacherId
                        && grant.ConsumedAt == null
                        && grant.RevokedAt == null,
                    ct
                )
        );

    public Task<bool> RequestConsumedAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        db.Set<TeacherActivationGrant>()
            .AnyAsync(grant => grant.ConsumedRequestId == requestId, ct);

    public void Add(TeacherActivationGrantSnapshot grant) =>
        db.Set<TeacherActivationGrant>().Add(new(grant));

    public async Task ConsumeAsync(
        Guid grantId,
        Guid requestId,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
            await db.Set<TeacherActivationGrant>().FindAsync([grantId], ct)
            ?? throw TeacherPartnershipErrors.Missing()
        ).Consume(requestId, now);

    public async Task RevokeAsync(
        Guid grantId,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
            await db.Set<TeacherActivationGrant>().FindAsync([grantId], ct)
            ?? throw TeacherPartnershipErrors.Missing()
        ).Revoke(now);

    private static TeacherActivationGrantSnapshot? Snapshot(
        TeacherActivationGrant? grant
    ) =>
        grant is null
            ? null
            : new(
                grant.Id,
                grant.LearnerId,
                grant.TeacherId,
                grant.IssuedBy,
                grant.IssuedAt,
                grant.ExpiresAt,
                grant.ConsumedAt,
                grant.ConsumedRequestId,
                grant.RevokedAt,
                grant.Reason
            );
}
