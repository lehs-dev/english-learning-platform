using EStudy.Application.Content;
using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public sealed class DiscussionCommentService(
    IDiscussionCommentStore comments,
    IDiscussionUnitOfWork unitOfWork,
    DiscussionAccessService access,
    ICoursePublications publications,
    IIdentityAccess identity,
    TimeProvider clock
) : IDiscussionCommentCommands
{
    public async Task AddAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        CreateDiscussionCommentRequest input,
        CancellationToken cancellationToken
    )
    {
        var text = DiscussionErrors.RequiredText(input.Text, 2000);
        if (input.RequestId == Guid.Empty)
            throw DiscussionErrors.Invalid("Thiếu mã yêu cầu bình luận.");
        var courseId = await access.RequireLessonAccessAsync(
            actor,
            versionId,
            lessonId,
            cancellationToken
        );
        try
        {
            await publications.InTransactionAsync(
                courseId,
                PublicationLock.Shared,
                async () =>
                {
                    await access.RequireLessonAccessAsync(
                        actor,
                        versionId,
                        lessonId,
                        cancellationToken
                    );
                    var earlier = await comments.FindAsync(
                        input.RequestId,
                        cancellationToken
                    );
                    if (earlier is not null)
                    {
                        DiscussionCommentPolicy.RequireReplayMatch(
                            earlier,
                            actor,
                            versionId,
                            lessonId,
                            input,
                            text
                        );
                        return true;
                    }
                    if (
                        input.ParentId is Guid parentId
                        && !await comments.IsVisibleRootAsync(
                            versionId,
                            lessonId,
                            parentId,
                            cancellationToken
                        )
                    )
                        throw DiscussionErrors.Missing();
                    comments.Add(
                        new(
                            input.RequestId,
                            versionId,
                            lessonId,
                            actor.Id,
                            actor.AccountKind,
                            input.ParentId,
                            text,
                            clock.GetUtcNow(),
                            null,
                            null,
                            Guid.NewGuid()
                        )
                    );
                    await unitOfWork.SaveNewAsync(cancellationToken);
                    return true;
                },
                cancellationToken
            );
        }
        catch (DuplicateDiscussionWriteException)
        {
            // The failed transaction has unwound before reading another writer's commit.
            unitOfWork.ResetAfterFailedWrite();
            var committed = await comments.FindAsync(
                input.RequestId,
                cancellationToken
            ) ?? throw DiscussionErrors.Conflict();
            DiscussionCommentPolicy.RequireReplayMatch(
                committed,
                actor,
                versionId,
                lessonId,
                input,
                text
            );
        }
    }

    public async Task ChangeAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ChangeDiscussionCommentRequest input,
        CancellationToken cancellationToken
    )
    {
        var text = input.Remove
            ? ""
            : DiscussionErrors.RequiredText(input.Text, 2000);
        var courseId = await access.RequireLessonAccessAsync(
            actor,
            versionId,
            lessonId,
            cancellationToken
        );
        await publications.InTransactionAsync(
            courseId,
            PublicationLock.Shared,
            async () =>
            {
                await access.RequireLessonAccessAsync(
                    actor,
                    versionId,
                    lessonId,
                    cancellationToken
                );
                var comment = await comments.FindScopedAsync(
                    versionId,
                    lessonId,
                    commentId,
                    cancellationToken
                );
                if (comment is null || comment.AuthorId != actor.Id)
                    throw DiscussionErrors.Missing();
                DiscussionCommentPolicy.RequireEditable(
                    comment,
                    input.Revision
                );
                var now = clock.GetUtcNow();
                comments.Update(
                    comment with
                    {
                        Text = input.Remove ? comment.Text : text,
                        RemovedAt = input.Remove ? now : comment.RemovedAt,
                        EditedAt = now,
                        Revision = Guid.NewGuid(),
                    },
                    input.Revision
                );
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return true;
            },
            cancellationToken
        );
    }

    public async Task HideAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ModerateDiscussionCommentRequest input,
        CancellationToken cancellationToken
    )
    {
        if (!DiscussionAccessService.CanModerateComments(actor))
            throw DiscussionErrors.CommentModerationDenied();
        var reason = DiscussionErrors.RequiredText(input.Reason, 500);
        var courseId = await access.RequireLessonAccessAsync(
            actor,
            versionId,
            lessonId,
            cancellationToken
        );
        await publications.InTransactionAsync(
            courseId,
            PublicationLock.Shared,
            async () =>
            {
                var current = await identity.GetActorAsync(
                    actor.Id,
                    cancellationToken
                );
                if (
                    current is null
                    || !DiscussionAccessService.CanModerateComments(current)
                )
                    throw DiscussionErrors.CommentModerationDenied();
                await access.RequireLessonAccessAsync(
                    current,
                    versionId,
                    lessonId,
                    cancellationToken
                );
                var comment = await comments.FindScopedAsync(
                    versionId,
                    lessonId,
                    commentId,
                    cancellationToken
                );
                if (comment is null || comment.AuthorId == actor.Id)
                    throw DiscussionErrors.Missing();
                DiscussionCommentPolicy.RequireEditable(
                    comment,
                    input.Revision
                );
                var now = clock.GetUtcNow();
                comments.Update(
                    comment with
                    {
                        RemovedAt = now,
                        Revision = Guid.NewGuid(),
                    },
                    input.Revision
                );
                unitOfWork.AddAudit(
                    new(
                        actor.Id,
                        "discussions.hide",
                        "DiscussionComment",
                        comment.Id,
                        now,
                        input.Revision,
                        new Dictionary<string, object?>
                        {
                            ["reason"] = reason,
                            ["visibleBefore"] = true,
                            ["visibleAfter"] = false,
                        }
                    )
                );
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return true;
            },
            cancellationToken
        );
    }
}
