using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public interface IDiscussionQueries
{
    Task<DiscussionThreadPageDto> ThreadsAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        int page,
        CancellationToken cancellationToken
    );
    Task<DiscussionInboxPageDto> InboxAsync(
        Actor actor,
        int page,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<DiscussionModeratorDto>> ModeratorsAsync(
        Actor actor,
        CancellationToken cancellationToken
    );
    Task<DiscussionReportPageDto> ReportQueueAsync(
        Actor actor,
        int page,
        string? status,
        string? scope,
        CancellationToken cancellationToken
    );
}
