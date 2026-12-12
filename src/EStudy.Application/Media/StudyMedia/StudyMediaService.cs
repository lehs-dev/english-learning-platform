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

/// <summary>Coordinates the media endpoint surface through focused application services.</summary>
public sealed class StudyMediaService(
    MediaAssetService assets,
    CourseMediaAuthoringService authoring,
    EditorialMediaService editorial,
    SessionMediaService sessions
) : IStudyMedia
{
    public Task<bool> EnabledAsync(Actor actor, CancellationToken ct) =>
        assets.EnabledAsync(actor, ct);

    public Task<MediaAssetView> UploadAsync(
        Actor actor,
        Guid expectedAccountId,
        Guid requestId,
        string? mime,
        Stream body,
        MediaUploadRights rights,
        CancellationToken ct
    ) =>
        assets.UploadAsync(
            actor,
            expectedAccountId,
            requestId,
            mime,
            body,
            rights,
            ct
        );

    public Task<MediaAssetView> ScanAsync(
        Actor actor,
        Guid id,
        MediaRevisionInput input,
        CancellationToken ct
    ) => assets.ScanAsync(actor, id, input, ct);

    public Task<CourseDto> AttachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) => authoring.AttachAsync(actor, versionId, blockId, input, ct);

    public Task<CourseDto> AddLessonMediaAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) =>
        authoring.AddLessonMediaAsync(
            actor,
            versionId,
            lessonId,
            blockId,
            input,
            ct
        );

    public Task<CourseDto> DetachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        MediaRevisionInput input,
        CancellationToken ct
    ) => authoring.DetachAsync(actor, versionId, blockId, input, ct);

    public Task<MediaAssetView> QuarantineAsync(
        Guid id,
        MediaQuarantineInput input,
        CancellationToken ct
    ) => assets.QuarantineAsync(id, input, ct);

    public Task<MediaBytes> OwnerContentAsync(
        Actor actor,
        Guid id,
        CancellationToken ct
    ) => assets.OwnerContentAsync(actor, id, ct);

    public Task RequireOwnedAudioAsync(
        Guid ownerId,
        Guid id,
        CancellationToken ct
    ) => assets.RequireOwnedAudioAsync(ownerId, id, ct);

    public Task<MediaBytes> ReviewerContentAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    ) => editorial.ReviewerContentAsync(actor, versionId, blockId, slot, ct);

    public Task<MediaBytes> DraftQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        authoring.DraftQuizAudioAsync(
            actor,
            versionId,
            lessonId,
            revision,
            blockId,
            questionId,
            ct
        );

    public Task<MediaBytes> ReviewerQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        editorial.ReviewerQuizAudioAsync(
            actor,
            versionId,
            blockId,
            questionId,
            ct
        );

    public Task<MediaBytes> SessionQuizAudioAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        sessions.SessionQuizAudioAsync(
            actor,
            sessionId,
            blockId,
            questionId,
            ct
        );

    public Task<VideoPlaybackDto> PlaybackAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    ) => sessions.PlaybackAsync(actor, sessionId, blockId, ct);

    public Task<MediaBytes> SessionContentAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    ) => sessions.SessionContentAsync(actor, sessionId, blockId, slot, ct);
}
