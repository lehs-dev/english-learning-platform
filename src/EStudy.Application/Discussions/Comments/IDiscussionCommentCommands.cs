using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public interface IDiscussionCommentCommands
{
    Task AddAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        CreateDiscussionCommentRequest input,
        CancellationToken cancellationToken
    );
    Task ChangeAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ChangeDiscussionCommentRequest input,
        CancellationToken cancellationToken
    );
    Task HideAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ModerateDiscussionCommentRequest input,
        CancellationToken cancellationToken
    );
}
