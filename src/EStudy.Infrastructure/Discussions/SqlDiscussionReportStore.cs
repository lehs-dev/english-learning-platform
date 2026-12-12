using EStudy.Application.Discussions;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Discussions;

internal sealed class SqlDiscussionReportStore(StudyDbContext db)
    : IDiscussionReportStore
{
    public async Task<DiscussionReportSnapshot?> FindAsync(
        Guid reportId,
        CancellationToken cancellationToken
    )
    {
        var row = await db.Set<DiscussionReportRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                report => report.Id == reportId,
                cancellationToken
            );
        return row is null ? null : DiscussionRowMapper.ReportSnapshot(row);
    }

    public Task<bool> ExistsAsync(
        Guid commentId,
        Guid reporterId,
        CancellationToken cancellationToken
    ) =>
        db.Set<DiscussionReportRow>()
            .AnyAsync(
                report =>
                    report.CommentId == commentId
                    && report.ReporterId == reporterId,
                cancellationToken
            );

    public void Add(DiscussionReportSnapshot report) =>
        db.Set<DiscussionReportRow>()
            .Add(DiscussionRowMapper.ReportRow(report));

    public void Update(DiscussionReportSnapshot report, Guid expectedRevision)
    {
        var row = db.Set<DiscussionReportRow>()
            .Local.SingleOrDefault(candidate => candidate.Id == report.Id)
            ?? DiscussionRowMapper.ReportRow(report);
        var entry = db.Attach(row);
        entry.Property(candidate => candidate.ModeratorId).CurrentValue =
            report.ModeratorId;
        entry.Property(candidate => candidate.ModeratorId).IsModified = true;
        entry.Property(candidate => candidate.InvestigationAt).CurrentValue =
            report.InvestigationAt;
        entry.Property(candidate => candidate.InvestigationAt).IsModified =
            true;
        entry.Property(candidate => candidate.InvestigationNote).CurrentValue =
            report.InvestigationNote;
        entry.Property(candidate => candidate.InvestigationNote).IsModified =
            true;
        entry.Property(candidate => candidate.ResolvedAt).CurrentValue =
            report.ResolvedAt;
        entry.Property(candidate => candidate.ResolvedAt).IsModified = true;
        entry.Property(candidate => candidate.HiddenOnResolution).CurrentValue =
            report.HiddenOnResolution;
        entry.Property(candidate => candidate.HiddenOnResolution).IsModified =
            true;
        entry.Property(candidate => candidate.Resolution).CurrentValue =
            report.Resolution;
        entry.Property(candidate => candidate.Resolution).IsModified = true;
        entry.Property(candidate => candidate.Revision).CurrentValue =
            report.Revision;
        entry.Property(candidate => candidate.Revision).OriginalValue =
            expectedRevision;
        entry.Property(candidate => candidate.Revision).IsModified = true;
    }
}
