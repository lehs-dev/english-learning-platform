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

using static TeacherProfileProjection;

internal sealed class SqlTeacherProfileQueries(
    StudyDbContext db,
    TeacherProfileSql visibility
) : ITeacherProfileQueries
{
    private const int PageSize = 20;
    private DbSet<TeacherProfileSnapshot> Snapshots =>
        db.Set<TeacherProfileSnapshot>();

    public async Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
        string? search,
        string? level,
        int page,
        CancellationToken ct
    )
    {
        var query = visibility.PublicSnapshots;
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s =>
                s.DisplayName.Contains(search) || s.Specialties.Contains(search)
            );
        if (!string.IsNullOrEmpty(level))
            query = query.Where(s => s.Levels.Contains("|" + level + "|"));
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(s => s.DisplayName)
            .ThenBy(s => s.ProfileId)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToArrayAsync(ct);
        return new(rows.Select(Public).ToArray(), page, total, PageSize);
    }

    public async Task<PublicTeacherProfile?> FindPublicAsync(
        Guid id,
        CancellationToken ct
    )
    {
        var row = await visibility.PublicSnapshots.SingleOrDefaultAsync(
            s => s.ProfileId == id,
            ct
        );
        return row is null ? null : Public(row);
    }

    public async Task<TeacherProfileSuggestions?> SuggestionsAsync(
        Guid teacherId,
        CancellationToken ct
    )
    {
        var result = await (
            from link in db.Set<TeacherAccountLink>().AsNoTracking()
            join application in db.Set<TeacherApplication>().AsNoTracking()
                on link.LearnerId equals application.ApplicantLearnerId
            where
                link.TeacherId == teacherId
                && application.Status == TeacherApplicationStatus.Approved
            orderby application.DecidedAt descending, application.Id
            select new TeacherProfileSuggestions(
                application.Form.Bio,
                application.Form.TeachingExperience,
                application.Form.QualificationSummary
            )
        ).FirstOrDefaultAsync(ct);
        return result;
    }

    public async Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
        Guid actor,
        int page,
        CancellationToken ct
    )
    {
        var query = visibility
            .Reviewable(actor)
            .AsNoTracking()
            .Where(p => p.Status == TeacherProfileStatus.Pending);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(p => p.SubmittedAt)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToArrayAsync(ct);
        var ids = rows.Select(p => p.Id).ToArray();
        var snapshotIds = rows.Where(p => p.ApprovedSnapshotId.HasValue)
            .Select(p => p.ApprovedSnapshotId!.Value)
            .ToArray();
        var snapshots = await Snapshots
            .AsNoTracking()
            .Where(s => snapshotIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);
        var visible = (
            await visibility
                .Visible.Where(p => ids.Contains(p.Id))
                .Select(p => p.Id)
                .ToArrayAsync(ct)
        ).ToHashSet();
        var views = rows.Select(p =>
                View(
                    p,
                    p.ApprovedSnapshotId is Guid id
                        ? snapshots.GetValueOrDefault(id)
                        : null,
                    visible.Contains(p.Id)
                )
            )
            .ToArray();
        return new(views, page, total, PageSize);
    }

    public async Task<TeacherProfileView> ViewAsync(
        TeacherPublicProfile profile,
        CancellationToken ct
    )
    {
        var approved = await Snapshots
            .AsNoTracking()
            .SingleOrDefaultAsync(
                s =>
                    s.Id == profile.ApprovedSnapshotId
                    && s.ProfileId == profile.Id,
                ct
            );
        return View(
            profile,
            approved,
            await visibility.Visible.AnyAsync(p => p.Id == profile.Id, ct)
        );
    }

    public Task<TeacherPublicProfile?> FindReviewableAsync(
        Guid reviewerId,
        Guid profileId,
        bool pendingOnly,
        CancellationToken ct
    )
    {
        var query = visibility.Reviewable(reviewerId).AsNoTracking();
        if (pendingOnly)
            query = query.Where(profile =>
                profile.Status == TeacherProfileStatus.Pending
            );
        return query.SingleOrDefaultAsync(
            profile => profile.Id == profileId,
            ct
        );
    }

    public Task<bool> IsReviewableAsync(
        Guid reviewerId,
        Guid profileId,
        CancellationToken ct
    ) =>
        visibility
            .Reviewable(reviewerId)
            .AnyAsync(profile => profile.Id == profileId, ct);
}
