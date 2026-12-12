namespace EStudy.Application.Discussions;

public interface IDiscussionReadStore
{
    Task<DiscussionThreadData> ReadThreadsAsync(
        Guid versionId,
        Guid lessonId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<DiscussionInboxItemDto>> ReadInboxAsync(
        Guid teacherId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<DiscussionModeratorDto>> ReadActiveModeratorsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<DiscussionReportItemDto>> ReadReportQueueAsync(
        DiscussionReportFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    );
}
