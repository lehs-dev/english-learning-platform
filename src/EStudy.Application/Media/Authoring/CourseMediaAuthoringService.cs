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

public sealed class CourseMediaAuthoringService(
    StudyMediaPolicy policy,
    IPrivilegedContentTransaction security,
    ICourseRepository courses,
    ICoursePublications publications,
    IStudyMediaUnitOfWork unitOfWork,
    IStudyMediaReadStore reads,
    IMediaAssetStore assets,
    StudyMediaReadAccess access,
    TimeProvider clock
)
{
    public Task<CourseDto> AttachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) => AttachAsync(actor, versionId, null, blockId, input, ct);

    public Task<CourseDto> AddLessonMediaAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) => AttachAsync(actor, versionId, lessonId, blockId, input, ct);

    private Task<CourseDto> AttachAsync(
        Actor actor,
        Guid versionId,
        Guid? lessonId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                policy.RequireEnabled();
                StudyMediaActorPolicy.RequireTeacher(
                    current,
                    input.ExpectedAccountId
                );
                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw Missing();
                await unitOfWork.AcquirePublicationAsync(
                    courseId,
                    PublicationLock.Exclusive,
                    ct
                );
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                var kind = input.Kind switch
                {
                    null or "video" => "video",
                    "audio" => "audio",
                    _ => throw new UseCaseException(
                        400,
                        "media.invalid_type",
                        "Chọn video hoặc âm thanh."
                    ),
                };
                var title = input.Title?.Trim();
                if (lessonId is Guid target)
                {
                    if (
                        input.Replace
                        || blockId == Guid.Empty
                        || title is not { Length: >= 1 and <= 160 }
                    )
                        throw new UseCaseException(
                            400,
                            "media.invalid_attachment",
                            "Nhập tên học liệu tối đa 160 ký tự."
                        );
                    var lesson = course.Lessons.SingleOrDefault(row =>
                        row.Id == target
                    ) ?? throw Missing();
                    if (
                        lesson.Blocks.SingleOrDefault(block =>
                            block.Id == blockId
                        ) is
                        { } prior
                    )
                    {
                        if (
                            prior.Video is { } media
                            && media.VideoAssetId == input.VideoAssetId
                            && media.CaptionsAssetId == input.CaptionsAssetId
                            && media.TranscriptAssetId
                                == input.TranscriptAssetId
                            && prior.IsAudio == (kind == "audio")
                        )
                            return CourseProjection.ToDto(course);
                        throw Stale();
                    }
                    if (await reads.ContentBlockExistsAsync(blockId, ct))
                        throw Stale();
                }
                if (course.Revision != input.Revision)
                    throw Stale();
                foreach (
                    var (id, mime) in new[]
                    {
                        ((Guid?)input.VideoAssetId, kind),
                        (input.CaptionsAssetId, "text/vtt"),
                        (input.TranscriptAssetId, "text/plain"),
                    }
                )
                {
                    if (id is not Guid assetId)
                        continue;
                    var asset = await assets.ReadAsync(assetId, ct);
                    MediaAccess.RequireOwnerRead(current, asset);
                    if (await access.ReadyAsync(assetId, mime, ct) is null)
                        throw new UseCaseException(
                            409,
                            "media.not_ready",
                            "Tệp đã chọn chưa đúng loại hoặc chưa sẵn sàng."
                        );
                }
                try
                {
                    if (lessonId is Guid newBlockLesson)
                        course.AddInstructionBlock(
                            newBlockLesson,
                            title!,
                            Guid.NewGuid(),
                            blockId
                        );
                    course.AttachVideo(
                        blockId,
                        input.VideoAssetId,
                        input.CaptionsAssetId,
                        input.TranscriptAssetId,
                        Guid.NewGuid(),
                        kind == "audio",
                        input.Replace
                    );
                    course.RecordContribution(current.Id);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(
                        ex.Code == "content.not_found" ? 404 : 409,
                        ex.Code,
                        ex.Message
                    );
                }
                Audit(
                    current.Id,
                    input.Replace ? "media.replace" : "media.attach",
                    versionId,
                    course.Revision,
                    new
                    {
                        blockId,
                        lessonId,
                        kind,
                        input.VideoAssetId,
                        input.CaptionsAssetId,
                        input.TranscriptAssetId,
                    }
                );
                await unitOfWork.SaveAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );

    public Task<CourseDto> DetachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        MediaRevisionInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                StudyMediaActorPolicy.RequireTeacher(
                    current,
                    input.ExpectedAccountId
                );
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                await unitOfWork.AcquirePublicationAsync(
                    course.CourseId,
                    PublicationLock.Exclusive,
                    ct
                );
                if (course.Revision != input.Revision)
                    throw Stale();
                try
                {
                    unitOfWork.Remove(
                        course.DetachMedia(blockId, Guid.NewGuid())
                    );
                    course.RecordContribution(current.Id);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(
                        ex.Code == "content.not_found" ? 404 : 409,
                        ex.Code,
                        ex.Message
                    );
                }
                Audit(
                    current.Id,
                    "media.detach",
                    versionId,
                    course.Revision,
                    new { blockId }
                );
                await unitOfWork.SaveAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );

    public Task<MediaBytes> DraftQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                policy.RequireEnabled();
                StudyMediaActorPolicy.RequireTeacher(current, actor.Id);
                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw Missing();
                await unitOfWork.AcquirePublicationAsync(
                    courseId,
                    PublicationLock.Shared,
                    ct
                );
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                if (
                    course.Revision != revision
                    || course.Status
                        is not (
                            PublicationStatus.Draft
                            or PublicationStatus.ChangesRequested
                        )
                )
                    throw Stale();
                var block = course
                    .Lessons.SingleOrDefault(lesson => lesson.Id == lessonId)
                    ?.Blocks.SingleOrDefault(row => row.Id == blockId)
                    ?? throw Missing();
                return await access.ReadQuizAudioAsync(
                    block.Payload,
                    block.Exercise?.AnswerJson,
                    block.SchemaVersion,
                    questionId,
                    ct
                );
            },
            ct
        );

    private void Audit(
        Guid actor,
        string action,
        Guid target,
        Guid correlation,
        object details
    ) =>
        unitOfWork.AddAudit(
            actor,
            action,
            target,
            clock.GetUtcNow(),
            correlation,
            details
        );
}
