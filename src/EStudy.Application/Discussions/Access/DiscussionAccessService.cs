using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public sealed class DiscussionAccessService(
    IDiscussionAccessStore access,
    IIdentityAccess identity
)
{
    public async Task<Guid> RequireLessonAccessAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    )
    {
        var courseId = actor.AccountKind switch
        {
            "Teacher" => await access.FindAuthoredCourseAsync(
                actor.Id,
                versionId,
                lessonId,
                cancellationToken
            ),
            "Learner" => await access.FindEnrolledCourseAsync(
                actor.Id,
                versionId,
                lessonId,
                cancellationToken
            ),
            _ => throw DiscussionErrors.Missing(),
        };
        return courseId ?? throw DiscussionErrors.Missing();
    }

    public async Task<Actor> RequireModeratorAsync(
        Guid accountId,
        CancellationToken cancellationToken
    )
    {
        var actor = await identity.GetActorAsync(accountId, cancellationToken);
        return CanReviewReports(actor)
            ? actor!
            : throw DiscussionErrors.ModerationDenied();
    }

    public static bool CanModerateComments(Actor actor) =>
        actor.AccountKind == "Teacher" && actor.Has(Permissions.Create);

    public static bool CanReviewReports(Actor? actor) =>
        actor?.AccountKind == "Admin"
        && actor.Has(Permissions.AdminAccess)
        && actor.Has(Permissions.Review);
}
