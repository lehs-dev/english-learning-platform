using EStudy.Application.Discussions;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Discussions;

internal sealed class SqlDiscussionCommentStore(StudyDbContext db)
    : IDiscussionCommentStore
{
    public async Task<DiscussionCommentSnapshot?> FindAsync(
        Guid commentId,
        CancellationToken cancellationToken
    )
    {
        var row = await db.Set<DiscussionCommentRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                comment => comment.Id == commentId,
                cancellationToken
            );
        return row is null ? null : DiscussionRowMapper.CommentSnapshot(row);
    }

    public async Task<DiscussionCommentSnapshot?> FindScopedAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        CancellationToken cancellationToken
    )
    {
        var row = await Scoped(versionId, lessonId)
            .SingleOrDefaultAsync(
                comment => comment.Id == commentId,
                cancellationToken
            );
        return row is null ? null : DiscussionRowMapper.CommentSnapshot(row);
    }

    public Task<bool> IsVisibleRootAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        CancellationToken cancellationToken
    ) =>
        Scoped(versionId, lessonId)
            .AnyAsync(
                comment =>
                    comment.Id == commentId
                    && comment.ParentId == null
                    && comment.RemovedAt == null,
                cancellationToken
            );

    public Task<bool> IsReportableAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        Guid reporterId,
        CancellationToken cancellationToken
    ) =>
        Scoped(versionId, lessonId)
            .AnyAsync(
                comment =>
                    comment.Id == commentId
                    && comment.AuthorId != reporterId
                    && comment.RemovedAt == null,
                cancellationToken
            );

    public void Add(DiscussionCommentSnapshot comment) =>
        db.Set<DiscussionCommentRow>()
            .Add(DiscussionRowMapper.CommentRow(comment));

    public void Update(DiscussionCommentSnapshot comment, Guid expectedRevision)
    {
        var row = db.Set<DiscussionCommentRow>()
            .Local.SingleOrDefault(candidate => candidate.Id == comment.Id)
            ?? DiscussionRowMapper.CommentRow(comment);
        var entry = db.Attach(row);
        entry.Property(candidate => candidate.Text).CurrentValue = comment.Text;
        entry.Property(candidate => candidate.Text).IsModified = true;
        entry.Property(candidate => candidate.EditedAt).CurrentValue =
            comment.EditedAt;
        entry.Property(candidate => candidate.EditedAt).IsModified = true;
        entry.Property(candidate => candidate.RemovedAt).CurrentValue =
            comment.RemovedAt;
        entry.Property(candidate => candidate.RemovedAt).IsModified = true;
        entry.Property(candidate => candidate.Revision).CurrentValue =
            comment.Revision;
        entry.Property(candidate => candidate.Revision).OriginalValue =
            expectedRevision;
        entry.Property(candidate => candidate.Revision).IsModified = true;
    }

    private IQueryable<DiscussionCommentRow> Scoped(
        Guid versionId,
        Guid lessonId
    ) =>
        db.Set<DiscussionCommentRow>()
            .AsNoTracking()
            .Where(comment =>
                comment.CourseVersionId == versionId
                && comment.LessonId == lessonId
            );
}
