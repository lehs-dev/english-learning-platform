using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using static EStudy.Application.Media.StudyMediaErrors;

namespace EStudy.Application.Media;

public sealed class EditorialMediaService(
    StudyMediaPolicy policy,
    IIdentityAccess identity,
    ICourseRepository courses,
    IStudyMediaUnitOfWork unitOfWork,
    IStudyMediaReadStore reads,
    StudyMediaReadAccess access,
    IGovernedAdminRead adminRead
)
{
    public Task<MediaBytes> ReviewerContentAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    ) =>
        ReadReviewerBlockAsync(
            actor,
            versionId,
            blockId,
            async block =>
            {
                if (block.Video is not { } attachment)
                    throw Missing();
                var set = await access.ReadSetAsync(
                    attachment,
                    block.IsAudio,
                    ct
                ) ?? throw Missing();
                return StudyMediaReadAccess.Slot(set, slot);
            },
            ct
        );

    public Task<MediaBytes> ReviewerQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        ReadReviewerBlockAsync(
            actor,
            versionId,
            blockId,
            block =>
                access.ReadQuizAudioAsync(
                    block.Payload,
                    block.Exercise?.AnswerJson,
                    block.SchemaVersion,
                    questionId,
                    ct
                ),
            ct
        );

    private Task<MediaBytes> ReadReviewerBlockAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        Func<ContentBlock, Task<MediaBytes>> read,
        CancellationToken ct
    ) =>
        adminRead.ExecuteAsync(
            Permissions.Review,
            false,
            async () =>
            {
                policy.RequireEnabled();
                var current = await identity.GetActorAsync(actor.Id, ct);
                if (
                    current?.AccountKind != "Admin"
                    || !current.Has(Permissions.AdminAccess)
                    || !current.Has(Permissions.Review)
                )
                    throw AccountGovernanceAuthority.Denied();
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || course.Status
                        is not (
                            PublicationStatus.InReview
                            or PublicationStatus.Approved
                        )
                    || !course.IsIndependent(current.Id)
                )
                    throw Missing();
                if (
                    course.Status == PublicationStatus.InReview
                    && course
                        .ReviewRequests.SingleOrDefault(row =>
                            row.Status == EditorialReviewStatus.Open
                        )
                        ?.AssignedReviewerId
                        is Guid assigned
                    && assigned != current.Id
                    && !current.Has(Permissions.AssignRoles)
                )
                    throw Missing();
                if (
                    await courses.FindLinkedAccountAsync(current.Id, ct)
                        is { } linked
                    && !course.IsIndependent(linked)
                )
                    throw Missing();
                await unitOfWork.AcquirePublicationAsync(
                    course.CourseId,
                    PublicationLock.Shared,
                    ct
                );
                if (await reads.IsVersionBlockedAsync(versionId, ct))
                    throw Missing();
                var block = course
                    .Lessons.SelectMany(l => l.Blocks)
                    .SingleOrDefault(b => b.Id == blockId)
                    ?? throw Missing();
                return await read(block);
            },
            ct
        );
}
