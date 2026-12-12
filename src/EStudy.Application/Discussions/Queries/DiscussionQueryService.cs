using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public sealed class DiscussionQueryService(
    IDiscussionReadStore queries,
    DiscussionAccessService access,
    IIdentityAccess identity,
    TimeProvider clock
) : IDiscussionQueries
{
    private const int PageSize = 15;

    public async Task<DiscussionThreadPageDto> ThreadsAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        int page,
        CancellationToken cancellationToken
    )
    {
        await access.RequireLessonAccessAsync(
            actor,
            versionId,
            lessonId,
            cancellationToken
        );
        page = Math.Clamp(page, 1, 1000);
        var data = await queries.ReadThreadsAsync(
            versionId,
            lessonId,
            page,
            PageSize,
            cancellationToken
        );
        var replies = data.Replies.ToLookup(comment => comment.ParentId);
        return new(
            page,
            data.Roots.Count > PageSize,
            DiscussionAccessService.CanModerateComments(actor),
            data.Roots.Take(PageSize)
                .Select(comment => new DiscussionThreadDto(
                    ProjectComment(comment, actor.Id, data.AuthorNames),
                    replies[comment.Id]
                        .Select(reply =>
                            ProjectComment(reply, actor.Id, data.AuthorNames)
                        )
                        .ToArray()
                ))
                .ToArray()
        );
    }

    public async Task<DiscussionInboxPageDto> InboxAsync(
        Actor actor,
        int page,
        CancellationToken cancellationToken
    )
    {
        if (actor.AccountKind != "Teacher")
            throw DiscussionErrors.Missing();
        page = Math.Clamp(page, 1, 1000);
        var items = await queries.ReadInboxAsync(
            actor.Id,
            page,
            PageSize,
            cancellationToken
        );
        return new(
            page,
            items.Count > PageSize,
            items.Take(PageSize).ToArray()
        );
    }

    public async Task<IReadOnlyList<DiscussionModeratorDto>> ModeratorsAsync(
        Actor actor,
        CancellationToken cancellationToken
    )
    {
        var current = await access.RequireModeratorAsync(
            actor.Id,
            cancellationToken
        );
        var candidates = await queries.ReadActiveModeratorsAsync(
            clock.GetUtcNow(),
            cancellationToken
        );
        var eligible = new List<DiscussionModeratorDto>();
        foreach (var candidate in candidates)
        {
            if (
                !current.Has(Permissions.AssignRoles)
                && candidate.Id != current.Id
            )
                continue;
            var moderator = await identity.GetActorAsync(
                candidate.Id,
                cancellationToken
            );
            if (DiscussionAccessService.CanReviewReports(moderator))
                eligible.Add(candidate);
        }
        return eligible;
    }

    public async Task<DiscussionReportPageDto> ReportQueueAsync(
        Actor actor,
        int page,
        string? status,
        string? scope,
        CancellationToken cancellationToken
    )
    {
        var current = await access.RequireModeratorAsync(
            actor.Id,
            cancellationToken
        );
        page = Math.Clamp(page, 1, 1000);
        var statusFilter = (status ?? "Open") switch
        {
            "Open" => DiscussionReportStatusFilter.Open,
            "Investigating" => DiscussionReportStatusFilter.Investigating,
            "Resolved" => DiscussionReportStatusFilter.Resolved,
            _ => throw DiscussionErrors.Invalid(
                "Chọn trạng thái báo cáo hợp lệ."
            ),
        };
        var scopeFilter = (scope ?? "All") switch
        {
            "All" => DiscussionReportScopeFilter.All,
            "Mine" => DiscussionReportScopeFilter.Mine,
            "Unassigned" => DiscussionReportScopeFilter.Unassigned,
            _ => throw DiscussionErrors.Invalid("Chọn phạm vi báo cáo hợp lệ."),
        };
        var canAssign = current.Has(Permissions.AssignRoles);
        var filter = new DiscussionReportFilter(
            current.Id,
            canAssign,
            statusFilter,
            scopeFilter
        );
        var items = await queries.ReadReportQueueAsync(
            filter,
            page,
            PageSize,
            cancellationToken
        );
        return new(
            page,
            items.Count > PageSize,
            items.Take(PageSize).ToArray(),
            canAssign
        );
    }

    private static DiscussionCommentDto ProjectComment(
        DiscussionCommentSnapshot comment,
        Guid viewerId,
        IReadOnlyDictionary<Guid, string?> names
    ) =>
        new(
            comment.Id,
            comment.RemovedAt.HasValue
                ? null
                : names.GetValueOrDefault(comment.AuthorId),
            comment.AuthorKind,
            comment.RemovedAt.HasValue ? "" : comment.Text,
            comment.CreatedAt,
            comment.EditedAt,
            comment.RemovedAt,
            comment.Revision,
            comment.AuthorId == viewerId
        );
}
