using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EditorialReviewQueryStore(StudyDbContext db)
    : IEditorialReviewQueries
{
    private IQueryable<EditorialReviewRow> QueueRows(
        bool includeReturned = false
    )
    {
        var versions = db
            .CourseVersions.AsNoTracking()
            .Where(c =>
                c.Status == PublicationStatus.InReview
                || c.Status == PublicationStatus.Approved
                || includeReturned
                    && c.Status == PublicationStatus.ChangesRequested
            );
        var rounds = db.ReviewRequests.AsNoTracking();
        var latestRounds = rounds.Where(review =>
            !rounds.Any(later =>
                later.CourseVersionId == review.CourseVersionId
                && later.Round > review.Round
            )
        );
        return from version in versions
            join review in latestRounds
                on version.Id equals review.CourseVersionId
                into latest
            from review in latest.DefaultIfEmpty()
            where
                (
                    review == null
                    && db.LegacyEditorialReviewEvidence.Any(e =>
                        e.CourseVersionId == version.Id
                    )
                )
                || (
                    includeReturned
                    && version.Status == PublicationStatus.ChangesRequested
                    && review != null
                    && review.Status == EditorialReviewStatus.Returned
                )
                || (
                    review != null
                    && review.Revision == version.Revision
                    && (
                        (
                            version.Status == PublicationStatus.InReview
                            && review.Status == EditorialReviewStatus.Open
                            && review.SubmittedRevision == version.Revision
                        )
                        || (
                            version.Status == PublicationStatus.Approved
                            && review.Status == EditorialReviewStatus.Approved
                            && review.DecidedBy != null
                            && review.DecidedBy == version.ReviewerId
                        )
                    )
                )
            select new EditorialReviewRow
            {
                VersionId = version.Id,
                CourseId = version.CourseId,
                AuthorId = version.AuthorId,
                TeacherName = db
                    .AccountStates.AsNoTracking()
                    .Where(account => account.UserId == version.AuthorId)
                    .Select(account => account.DisplayName)
                    .FirstOrDefault(),
                VersionNumber = version.Number,
                Title = version.Title,
                Level = version.Level,
                Status = version.Status,
                Revision = version.Revision,
                RequestId = (Guid?)review!.Id,
                Round = (int?)review.Round,
                AssignedReviewerId = review.AssignedReviewerId,
                AssignmentRevision = review.AssignmentRevision,
            };
    }

    public async Task<EditorialReviewPage> ListAsync(
        EditorialReviewFilter filter,
        CancellationToken ct
    )
    {
        var query = QueueRows(
            includeReturned: filter.Status
                is null
                    or PublicationStatus.ChangesRequested
        );
        if (filter.Status.HasValue)
            query = query.Where(c => c.Status == filter.Status.Value);
        if (filter.Search is { Length: > 0 } search)
            query = Guid.TryParse(search, out var id)
                ? query.Where(row =>
                    row.CourseId == id
                    || row.VersionId == id
                    || row.AuthorId == id
                )
                : query.Where(row =>
                    row.Title.Contains(search)
                    || (
                        row.TeacherName != null
                        && row.TeacherName.Contains(search)
                    )
                );
        var total = await query.CountAsync(ct);
        // Order before Skip/Take; Id breaks ties even under case-insensitive SQL collation.
        var rows = await query
            .OrderBy(c => c.Title)
            .ThenBy(c => c.VersionId)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);
        var items = rows.Select(c => c.ToItem()).ToArray();
        var totalPages =
            total / filter.PageSize + (total % filter.PageSize == 0 ? 0 : 1);
        return new EditorialReviewPage(
            items,
            total,
            filter.Page,
            filter.PageSize,
            totalPages
        );
    }

    public async Task<EditorialReviewItem?> FindItemAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        (
            await QueueRows()
                .SingleOrDefaultAsync(c => c.VersionId == versionId, ct)
        )?.ToItem();

    public async Task<EditorialReviewDetail?> DetailAsync(
        EditorialReviewItem item,
        CancellationToken ct
    )
    {
        // Recheck the selection in the statement that reads the nested content.
        var matchingRows = QueueRows()
            .Where(row =>
                row.VersionId == item.CourseVersionId
                && row.Revision == item.Revision
                && row.RequestId == item.ReviewRequestId
                && row.AssignmentRevision == item.AssignmentRevision
            );
        var version = await db
            .CourseVersions.AsNoTracking()
            .Where(c =>
                c.Id == item.CourseVersionId
                && c.Revision == item.Revision
                && matchingRows.Any()
            )
            .Include(c => c.Sections)
                .ThenInclude(s => s.Lessons)
                    .ThenInclude(l => l.Blocks)
                        .ThenInclude(b => b.Exercise)
            .Include(c => c.Topics)
            .AsSingleQuery()
            .SingleOrDefaultAsync(ct);
        if (version is null)
            return null;
        var activeVersionId = await db.Set<PublicationWindow>()
            .AsNoTracking()
            .Where(window =>
                window.CourseId == version.CourseId && window.EndedAt == null
            )
            .Select(window => (Guid?)window.CourseVersionId)
            .SingleOrDefaultAsync(ct);
        return new EditorialReviewDetail(
            item,
            CourseProjection.ToDto(version),
            version.ReviewerId,
            activeVersionId
        );
    }
}
