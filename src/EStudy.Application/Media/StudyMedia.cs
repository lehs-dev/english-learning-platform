using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;

namespace EStudy.Application.Media;

public sealed record MediaAssetView(Guid Id, string MimeType, long ByteLength, string Status, Guid Revision, string Attribution);
public sealed record MediaUploadRights(bool OwnsRights = false, string? Attribution = null);
public sealed record MediaRevisionInput(Guid ExpectedAccountId, Guid Revision);
public sealed record MediaQuarantineInput(Guid ExpectedAccountId, Guid Revision, string? Reason);
public sealed record VideoAttachInput(Guid ExpectedAccountId, Guid Revision, Guid VideoAssetId, Guid? CaptionsAssetId = null,
    Guid? TranscriptAssetId = null, string? Kind = null, bool Replace = false, string? Title = null);
public sealed record MediaBytes(byte[] Content, string MimeType);

public interface IStudyMedia
{
    Task<bool> EnabledAsync(Actor actor, CancellationToken ct);
    Task<MediaAssetView> UploadAsync(Actor actor, Guid expectedAccountId, Guid requestId, string? mime, Stream body,
        MediaUploadRights rights, CancellationToken ct);
    Task<MediaAssetView> ScanAsync(Actor actor, Guid id, MediaRevisionInput input, CancellationToken ct);
    Task<CourseDto> AttachAsync(Actor actor, Guid versionId, Guid blockId, VideoAttachInput input, CancellationToken ct);
    Task<CourseDto> AddLessonMediaAsync(Actor actor, Guid versionId, Guid lessonId, Guid blockId, VideoAttachInput input, CancellationToken ct);
    Task<CourseDto> DetachAsync(Actor actor, Guid versionId, Guid blockId, MediaRevisionInput input, CancellationToken ct);
    Task<MediaAssetView> QuarantineAsync(Guid id, MediaQuarantineInput input, CancellationToken ct);
    Task<MediaBytes> OwnerContentAsync(Actor actor, Guid id, CancellationToken ct);
    Task RequireOwnedAudioAsync(Guid ownerId, Guid id, CancellationToken ct);
    Task<MediaBytes> ReviewerContentAsync(Actor actor, Guid versionId, Guid blockId, string slot, CancellationToken ct);
    Task<MediaBytes> DraftQuizAudioAsync(Actor actor, Guid versionId, Guid lessonId, Guid revision, Guid blockId, string questionId, CancellationToken ct);
    Task<MediaBytes> ReviewerQuizAudioAsync(Actor actor, Guid versionId, Guid blockId, string questionId, CancellationToken ct);
    Task<MediaBytes> SessionQuizAudioAsync(Actor actor, Guid sessionId, Guid blockId, string questionId, CancellationToken ct);
    Task<VideoPlaybackDto> PlaybackAsync(Actor actor, Guid sessionId, Guid blockId, CancellationToken ct);
    Task<MediaBytes> SessionContentAsync(Actor actor, Guid sessionId, Guid blockId, string slot, CancellationToken ct);
}
