namespace EStudy.Application.Discussions;

public interface IDiscussionCommentStore
{
    Task<DiscussionCommentSnapshot?> FindAsync(
        Guid commentId,
        CancellationToken cancellationToken
    );
    Task<DiscussionCommentSnapshot?> FindScopedAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        CancellationToken cancellationToken
    );
    Task<bool> IsVisibleRootAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        CancellationToken cancellationToken
    );
    Task<bool> IsReportableAsync(
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        Guid reporterId,
        CancellationToken cancellationToken
    );
    void Add(DiscussionCommentSnapshot comment);
    void Update(DiscussionCommentSnapshot comment, Guid expectedRevision);
}
