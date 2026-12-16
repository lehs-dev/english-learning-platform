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

public sealed class MediaPlaybackSource(
    IStudyMediaReadStore reads,
    StudyMediaReadAccess access
) : IVideoSessionQueries, IVideoPlaybackSource
{
    internal MediaBytes? VideoBytes { get; private set; }
    internal MediaBytes? CaptionsBytes { get; private set; }

    internal void ResetBytes() => VideoBytes = CaptionsBytes = null;

    public Task<VideoSessionPin?> GetAsync(
        Guid sessionId,
        Guid actorId,
        CancellationToken ct
    ) => reads.ReadSessionPinAsync(sessionId, actorId, false, ct);

    public async Task<VideoReadSnapshot?> ReadAuthorizedAsync(
        Guid actorId,
        Guid sessionId,
        Guid enrollmentId,
        Guid courseVersionId,
        Guid lessonId,
        Guid blockId,
        CancellationToken ct
    )
    {
        var pin = await GetAsync(sessionId, actorId, ct);
        if (
            pin is null
            || pin.EnrollmentId != enrollmentId
            || pin.CourseVersionId != courseVersionId
            || pin.LessonId != lessonId
            || !await reads.CanReadPublishedAsync(courseVersionId, ct)
        )
            return null;
        var frozen = await reads.ReadSessionInstructionAsync(
            sessionId,
            blockId,
            ct
        );
        if (frozen is null || !ContentBlock.HasVideoPayload(frozen))
            return null;
        if (
            !await reads.HasInstructionBlockAsync(blockId, lessonId, ct)
            || !await reads.HasLessonAsync(lessonId, courseVersionId, ct)
        )
            return null;
        var attachment = await reads.ReadAttachmentAsync(blockId, ct);
        if (attachment is null)
            return new(
                courseVersionId,
                lessonId,
                blockId,
                null,
                null,
                null,
                null
            );
        var audio = ContentBlock.IsAudioPayload(frozen);
        var set = await access.ReadSetAsync(attachment, audio, ct);
        if (set is null)
            return new(
                courseVersionId,
                lessonId,
                blockId,
                null,
                null,
                null,
                null
            );
        VideoBytes = new(set.Video.Bytes, set.Video.Asset.MimeType);
        CaptionsBytes = set.Captions is { } captions
            ? new(captions.Bytes, captions.Asset.MimeType)
            : null;
        var transcript = set.Transcript;
        return new(
            courseVersionId,
            lessonId,
            blockId,
            StudyMediaReadAccess.Resource(set.Video.Asset),
            set.Captions is { } track
                ? StudyMediaReadAccess.Resource(track.Asset)
                : null,
            transcript is null
                ? null
                : StudyMediaReadAccess.Resource(transcript.Asset),
            transcript is null
                ? null
                : Encoding.UTF8.GetString(transcript.Bytes),
            audio ? "audio" : "video",
            AllowMissingCompanions: true
        );
    }
}
