using EStudy.Application.Discussions;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Discussions;

internal sealed class SqlDiscussionReadStore(StudyDbContext db)
    : IDiscussionReadStore
{
    private IQueryable<DiscussionCommentRow> Comments =>
        db.Set<DiscussionCommentRow>();
    private IQueryable<DiscussionReportRow> Reports =>
        db.Set<DiscussionReportRow>();

    public async Task<DiscussionThreadData> ReadThreadsAsync(
        Guid versionId,
        Guid lessonId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    )
    {
        var scoped = Comments
            .AsNoTracking()
            .Where(comment =>
                comment.CourseVersionId == versionId
                && comment.LessonId == lessonId
            );
        var roots = await scoped
            .Where(comment => comment.ParentId == null)
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToArrayAsync(cancellationToken);
        var rootIds = roots
            .Take(pageSize)
            .Select(comment => comment.Id)
            .ToArray();
        var replies = await scoped
            .Where(comment =>
                comment.ParentId.HasValue
                && rootIds.Contains(comment.ParentId.Value)
            )
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToArrayAsync(cancellationToken);
        var authorIds = roots
            .Concat(replies)
            .Select(comment => comment.AuthorId)
            .Distinct()
            .ToArray();
        var names = await db
            .AccountStates.AsNoTracking()
            .Where(account => authorIds.Contains(account.UserId))
            .ToDictionaryAsync(
                account => account.UserId,
                account => account.DisplayName,
                cancellationToken
            );
        return new(
            roots.Select(DiscussionRowMapper.CommentSnapshot).ToArray(),
            replies.Select(DiscussionRowMapper.CommentSnapshot).ToArray(),
            names
        );
    }

    public async Task<IReadOnlyList<DiscussionInboxItemDto>> ReadInboxAsync(
        Guid teacherId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    ) =>
        await (
            from comment in Comments.AsNoTracking()
            join version in db.CourseVersions.AsNoTracking()
                on comment.CourseVersionId equals version.Id
            join lesson in db.Set<Lesson>().AsNoTracking()
                on comment.LessonId equals lesson.Id
            where
                version.AuthorId == teacherId
                && version.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
                && comment.ParentId == null
                && comment.AuthorKind == "Learner"
                && comment.RemovedAt == null
                && !Comments.Any(reply =>
                    reply.ParentId == comment.Id
                    && reply.AuthorId == teacherId
                    && reply.RemovedAt == null
                )
            orderby comment.CreatedAt descending, comment.Id
            select new DiscussionInboxItemDto(
                comment.Id,
                comment.CourseVersionId,
                comment.LessonId,
                version.Title,
                lesson.Title,
                comment.Text,
                comment.CreatedAt
            )
        )
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToArrayAsync(cancellationToken);

    public async Task<
        IReadOnlyList<DiscussionModeratorDto>
    > ReadActiveModeratorsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    ) =>
        await (
            from state in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking() on state.UserId equals user.Id
            where
                state.AccountKind == "Admin"
                && state.ActivationState == "Active"
                && !state.IsSuspended
                && user.EmailConfirmed
                && (
                    !user.LockoutEnabled
                    || user.LockoutEnd == null
                    || user.LockoutEnd <= now
                )
            orderby state.DisplayName, state.UserId
            select new DiscussionModeratorDto(state.UserId, state.DisplayName)
        ).ToArrayAsync(cancellationToken);

    public async Task<
        IReadOnlyList<DiscussionReportItemDto>
    > ReadReportQueueAsync(
        DiscussionReportFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    )
    {
        var query = Reports.AsNoTracking();
        if (!filter.CanAssign)
            query = query.Where(report =>
                report.ModeratorId == null
                || report.ModeratorId == filter.ModeratorId
            );
        query = filter.Status switch
        {
            DiscussionReportStatusFilter.Open => query.Where(report =>
                report.ResolvedAt == null
            ),
            DiscussionReportStatusFilter.Investigating => query.Where(report =>
                report.ResolvedAt == null && report.InvestigationAt != null
            ),
            DiscussionReportStatusFilter.Resolved => query.Where(report =>
                report.ResolvedAt != null
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(filter)),
        };
        query = filter.Scope switch
        {
            DiscussionReportScopeFilter.All => query,
            DiscussionReportScopeFilter.Mine => query.Where(report =>
                report.ModeratorId == filter.ModeratorId
            ),
            DiscussionReportScopeFilter.Unassigned => query.Where(report =>
                report.ModeratorId == null
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(filter)),
        };
        return await (
            from report in query
            join comment in Comments.AsNoTracking()
                on report.CommentId equals comment.Id
            orderby report.CreatedAt descending, report.Id
            select new DiscussionReportItemDto(
                report.Id,
                report.CommentId,
                report.Reason,
                report.CreatedAt,
                report.Revision,
                report.ModeratorId,
                report.InvestigationAt,
                report.InvestigationNote,
                report.ResolvedAt,
                report.Resolution,
                report.HiddenOnResolution,
                comment.CourseVersionId,
                comment.LessonId,
                comment.Text,
                comment.RemovedAt
            )
        )
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToArrayAsync(cancellationToken);
    }
}
