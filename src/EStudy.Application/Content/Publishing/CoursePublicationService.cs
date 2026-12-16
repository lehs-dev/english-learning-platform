using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;

namespace EStudy.Application.Content;

// Mutations that depend on the active version must acquire the same exclusive course lock.
public sealed class CoursePublicationService(
    ICourseRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IEditorialReviewAuditWriter reviewAudit,
    ICoursePublications publications,
    IPrivilegedContentTransaction security
)
{
    public Task<CourseDto> CloneAsync(
        Actor actor,
        Guid sourceId,
        Guid revision,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => CloneCoreAsync(current, sourceId, revision, ct),
            ct
        );

    public Task<CourseDto> PublishAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        Guid? requestId = null,
        Guid? expectedActiveVersionId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Publish,
            current =>
                PublishCoreAsync(
                    current,
                    id,
                    revision,
                    ct,
                    requestId,
                    expectedActiveVersionId
                ),
            ct
        );

    public Task<CourseDto> ArchiveAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => ArchiveCoreAsync(current, id, revision, ct),
            ct
        );

    private async Task<CourseDto> CloneCoreAsync(
        Actor actor,
        Guid sourceId,
        Guid revision,
        CancellationToken ct
    )
    {
        Require(actor, Permissions.Create);
        var courseId = await publications.FindCourseIdAsync(sourceId, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        return await publications.InTransactionAsync(
            courseId,
            PublicationLock.Exclusive,
            async () =>
            {
                var source = await ForAuthorAsync(
                    repository,
                    actor,
                    sourceId,
                    revision,
                    ct
                );

                var latest = await repository.FindLatestOwnedVersionNumberAsync(
                    courseId,
                    source.AuthorId,
                    ct
                )
                    ?? throw new UseCaseException(
                        409,
                        "content.ownership_recovery_required",
                        "The course ownership history requires review."
                    );
                if (latest == int.MaxValue)
                    throw new UseCaseException(
                        409,
                        "content.version_limit",
                        "No further version numbers are available."
                    );

                var ids = source
                    .SnapshotEntityIds()
                    .Distinct()
                    .ToDictionary(id => id, _ => Guid.NewGuid());
                CourseVersion draft;
                try
                {
                    draft = source.CloneAsDraft(
                        latest + 1,
                        Guid.NewGuid(),
                        ids,
                        clock.GetUtcNow()
                    );
                    draft.RecordContribution(actor.Id);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(409, ex.Code, ex.Message);
                }
                repository.Add(draft);
                await unitOfWork.CommitAsync(ct);
                return CourseProjection.ToDto(draft);
            },
            ct
        );
    }

    private async Task<CourseDto> ArchiveCoreAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct
    )
    {
        Require(actor, Permissions.Create);
        var courseId = await publications.FindCourseIdAsync(id, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Không tìm thấy khóa học."
            );
        return await publications.InTransactionAsync(
            courseId,
            PublicationLock.Exclusive,
            async () =>
            {
                var course = await repository.FindAsync(id, ct);
                if (course is null || course.AuthorId != actor.Id)
                    throw new UseCaseException(
                        404,
                        "content.not_found",
                        "Không tìm thấy khóa học."
                    );
                if (course.Revision != revision)
                    throw new UseCaseException(
                        409,
                        "content.stale_revision",
                        "Khóa học đã thay đổi. Hãy tải lại."
                    );
                var active = await publications.FindActiveAsync(courseId, ct);
                if (
                    active is null
                    || active.Window.CourseVersionId != id
                    || active.IsBlocked
                )
                    throw new UseCaseException(
                        409,
                        "content.archive_unavailable",
                        "Chỉ lưu trữ được khóa đang công bố và có thể truy cập."
                    );
                var now = clock.GetUtcNow();
                try
                {
                    course.Archive(now, Guid.NewGuid());
                    active.Window.End(now);
                }
                catch (DomainException error)
                {
                    throw new UseCaseException(409, error.Code, error.Message);
                }
                reviewAudit.Add(
                    new(
                        actor.Id,
                        EditorialReviewAction.Archive,
                        id,
                        null,
                        revision,
                        course.Revision,
                        now,
                        active.Window.Id
                    )
                );
                await unitOfWork.CommitAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );
    }

    private async Task<CourseDto> PublishCoreAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        Guid? requestId,
        Guid? expectedActiveVersionId
    )
    {
        RequireAdmin(actor, Permissions.Publish);
        var courseId = await publications.FindCourseIdAsync(id, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        return await publications.InTransactionAsync(
            courseId,
            PublicationLock.Exclusive,
            async () =>
            {
                var course = await repository.FindAsync(id, ct)
                    ?? throw new UseCaseException(
                        404,
                        "content.not_found",
                        "Course not found."
                    );
                RequireCurrentRevision(course, revision);

                var current = await publications.FindActiveAsync(courseId, ct);
                if (current?.Window.CourseVersionId != expectedActiveVersionId)
                    throw new UseCaseException(
                        409,
                        "content.publication_changed",
                        "Refresh the active publication and retry."
                    );
                var latest = current?.VersionNumber
                    ?? await publications.FindLatestArchivedNumberAsync(
                        courseId,
                        ct
                    );
                if (latest.HasValue && course.Number <= latest.Value)
                    throw new UseCaseException(
                        409,
                        "content.publication_order",
                        "Supersession requires a newer course version."
                    );

                await RequireLinkedIndependenceAsync(
                    repository,
                    course,
                    actor.Id,
                    "content.self_publish",
                    ct
                );
                if (course.ReviewerId is Guid reviewer)
                    await RequireLinkedIndependenceAsync(
                        repository,
                        course,
                        reviewer,
                        "content.self_publish",
                        ct
                    );
                await repository.RequireReadyMediaAsync(course, ct);
                var round = course.ApprovedReviewRequestId;
                var now = clock.GetUtcNow();
                PublicationWindow next;
                try
                {
                    course.Publish(actor.Id, now, Guid.NewGuid(), requestId);
                    next = PublicationWindow.Open(
                        Guid.NewGuid(),
                        course,
                        actor.Id,
                        now
                    );
                    current?.Window.End(now);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(409, ex.Code, ex.Message);
                }

                // SQL Server checks the unique active index per statement. Flush
                // the close before inserting its replacement in the same transaction.
                if (current is not null)
                    await unitOfWork.CommitAsync(ct);
                publications.Add(next);
                reviewAudit.Add(
                    new(
                        actor.Id,
                        EditorialReviewAction.Publish,
                        course.Id,
                        round,
                        revision,
                        course.Revision,
                        now,
                        next.Id,
                        current?.Window.Id,
                        current?.Window.CourseVersionId
                    )
                );
                await unitOfWork.CommitAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );
    }
}
