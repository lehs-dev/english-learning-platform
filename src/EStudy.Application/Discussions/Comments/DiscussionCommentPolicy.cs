using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public static class DiscussionCommentPolicy
{
    public static void RequireReplayMatch(
        DiscussionCommentSnapshot stored,
        Actor actor,
        Guid versionId,
        Guid lessonId,
        CreateDiscussionCommentRequest input,
        string normalizedText
    )
    {
        if (
            stored.AuthorId != actor.Id
            || stored.CourseVersionId != versionId
            || stored.LessonId != lessonId
            || stored.ParentId != input.ParentId
            || stored.Text != normalizedText
            || stored.RemovedAt.HasValue
        )
            throw DiscussionErrors.Conflict();
    }

    public static void RequireEditable(
        DiscussionCommentSnapshot comment,
        Guid expectedRevision
    )
    {
        if (comment.Revision != expectedRevision || comment.RemovedAt.HasValue)
            throw DiscussionErrors.Conflict();
    }
}
