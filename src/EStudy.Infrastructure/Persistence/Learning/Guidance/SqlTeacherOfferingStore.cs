using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherOfferingStore(
    StudyDbContext db,
    TeacherGuidanceSql scope
) : ITeacherOfferingStore
{
    private const int Size = TeacherGuidanceSql.Size;
    private DbSet<TeacherOffering> Offerings => db.Set<TeacherOffering>();

    public Task<bool> VisibleProfileExistsAsync(
        Guid profileId,
        CancellationToken ct
    ) =>
        TeacherAccessQuery
            .VisibleProfiles(db)
            .AnyAsync(profile => profile.Id == profileId, ct);

    public async Task<GuidedPage<PublicOffering>> ReadPublicPageAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    )
    {
        var query = scope.PublicOffers(profileId);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(offering => offering.Title)
            .ThenBy(offering => offering.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        return new(
            rows.Select(row => row.ToDto()).ToArray(),
            total,
            page,
            Size
        );
    }

    public async Task<GuidedPage<OfferingView>> ReadOwnPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    )
    {
        var query = Offerings
            .AsNoTracking()
            .Where(offering => offering.TeacherId == teacherId);
        var total = await query.CountAsync(ct);
        var rows = await scope
            .Views(
                query
                    .OrderByDescending(offering => offering.CreatedAt)
                    .ThenBy(offering => offering.Id)
                    .Skip((page - 1) * Size)
                    .Take(Size)
            )
            .ToArrayAsync(ct);
        return new(rows, total, page, Size);
    }

    public Task<bool> CanGuideCourseAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.CourseVersions.AnyAsync(
            version =>
                version.CourseId == courseId
                && (
                    version.AuthorId == teacherId
                    || db.Set<TeacherCourseScope>()
                        .Any(access =>
                            access.TeacherId == teacherId
                            && access.CourseId == courseId
                            && access.Guidance
                        )
                )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == courseId
                    && other.AuthorId != version.AuthorId
                ),
            ct
        );

    public Task<bool> HasCurrentVersionAsync(
        Guid courseId,
        CancellationToken ct
    ) =>
        scope.CurrentVersions.AnyAsync(
            version => version.CourseId == courseId,
            ct
        );

    public Task<bool> HasVisibleTeacherProfileAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        TeacherAccessQuery
            .VisibleProfiles(db)
            .AnyAsync(profile => profile.TeacherId == teacherId, ct);

    public Task<TeacherOffering?> FindOwnedAsync(
        Guid offeringId,
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        Offerings.SingleOrDefaultAsync(
            offering =>
                offering.Id == offeringId
                && offering.TeacherId == teacherId
                && offering.CourseId == courseId,
            ct
        );

    public Task<bool> ExistsAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) =>
        Offerings.AnyAsync(
            offering =>
                offering.TeacherId == teacherId
                && offering.CourseId == courseId,
            ct
        );

    public void Add(TeacherOffering offering) => Offerings.Add(offering);

    public Task<OfferingView> ReadViewAsync(
        Guid offeringId,
        CancellationToken ct
    ) =>
        scope
            .Views(
                Offerings
                    .AsNoTracking()
                    .Where(offering => offering.Id == offeringId)
            )
            .SingleAsync(ct);

    public Task<TeacherOffering?> FindAsync(
        Guid offeringId,
        CancellationToken ct
    ) =>
        Offerings
            .AsNoTracking()
            .SingleOrDefaultAsync(offering => offering.Id == offeringId, ct);

    public async Task<PublicOffering?> FindPublicAsync(
        Guid offeringId,
        CancellationToken ct
    ) =>
        (
            await scope
                .PublicOffers()
                .SingleOrDefaultAsync(offering => offering.Id == offeringId, ct)
        )?.ToDto();

    public Task<string> ReadTeacherNameAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        (
            from profile in TeacherAccessQuery.VisibleProfiles(db)
            join snapshot in db.Set<TeacherProfileSnapshot>()
                on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
            where
                profile.TeacherId == teacherId
                && snapshot.Outcome == TeacherProfileStatus.Approved
            select snapshot.DisplayName
        ).SingleAsync(ct);
}
