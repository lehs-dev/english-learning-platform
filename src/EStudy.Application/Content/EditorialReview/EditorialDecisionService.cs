using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;
using static EStudy.Application.Content.CourseMutationErrors;

namespace EStudy.Application.Content;

public sealed class EditorialDecisionService(
    ICourseRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IEditorialReviewAuditWriter reviewAudit,
    IPrivilegedContentTransaction security
)
{
    public Task<CourseDto> ApproveAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        Guid? requestId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Approve,
            current =>
                RecordReviewAsync(
                    current,
                    id,
                    revision,
                    Permissions.Approve,
                    EditorialReviewAction.Approve,
                    (course, next, now) =>
                        course.Approve(current.Id, next, now, requestId),
                    ct
                ),
            ct
        );

    public Task<CourseDto> ReturnAsync(
        Actor actor,
        Guid id,
        Guid revision,
        string note,
        CancellationToken ct,
        Guid? requestId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Review,
            current =>
                RecordReviewAsync(
                    current,
                    id,
                    revision,
                    Permissions.Review,
                    EditorialReviewAction.Return,
                    (course, next, now) =>
                        course.RequestChanges(
                            current.Id,
                            note,
                            next,
                            now,
                            requestId
                        ),
                    ct
                ),
            ct
        );

    private async Task<CourseDto> RecordReviewAsync(
        Actor actor,
        Guid id,
        Guid expectedRevision,
        string permission,
        EditorialReviewAction action,
        Action<CourseVersion, Guid, DateTimeOffset> transition,
        CancellationToken ct
    )
    {
        RequireAdmin(actor, permission);
        var course = await repository.FindAsync(id, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        RequireCurrentRevision(course, expectedRevision);
        await RequireLinkedIndependenceAsync(
            repository,
            course,
            actor.Id,
            "content.self_review",
            ct
        );
        if (action == EditorialReviewAction.Approve)
            await repository.RequireReadyMediaAsync(course, ct);

        var round = course.OpenReviewRequestId;
        var now = clock.GetUtcNow();
        ApplyChange(() => transition(course, Guid.NewGuid(), now));
        reviewAudit.Add(
            new(
                actor.Id,
                action,
                course.Id,
                round,
                expectedRevision,
                course.Revision,
                now
            )
        );
        await unitOfWork.CommitAsync(ct);
        return CourseProjection.ToDto(course);
    }
}
