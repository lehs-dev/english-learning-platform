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

public sealed class StudyMediaReadAccess(
    IMediaAssetStore assets,
    StudyMediaPolicy policy
)
{
    internal async Task<ReadyMediaAsset?> ReadyAsync(
        Guid id,
        string mime,
        CancellationToken ct,
        Guid? ownerId = null
    )
    {
        var asset = await assets.ReadAsync(id, ct);
        if (
            asset is null
            || (ownerId.HasValue && asset.OwnerId != ownerId)
            || asset.Status != MediaStatus.Ready
            || !StudyMediaPolicy.Matches(asset.MimeType, mime)
            || !policy.IsApproved(asset)
        )
            return null;
        return await assets.ReadVerifiedAsync(asset, ct) is { } bytes
            ? new(asset, bytes)
            : null;
    }

    internal async Task<ReadyMediaSet?> ReadSetAsync(
        VideoAttachment attachment,
        bool audio,
        CancellationToken ct
    )
    {
        var video = await ReadyAsync(
            attachment.VideoAssetId,
            audio ? "audio" : "video",
            ct
        );
        var captions = attachment.CaptionsAssetId is Guid captionId
            ? await ReadyAsync(captionId, "text/vtt", ct)
            : null;
        var transcript = attachment.TranscriptAssetId is Guid transcriptId
            ? await ReadyAsync(transcriptId, "text/plain", ct)
            : null;
        return
            video is null
            || attachment.CaptionsAssetId.HasValue && captions is null
            || attachment.TranscriptAssetId.HasValue && transcript is null
            ? null
            : new(video, captions, transcript);
    }

    internal static MediaBytes Slot(ReadyMediaSet set, string slot)
    {
        var asset = (
            slot switch
            {
                "content" => set.Video,
                "captions" => set.Captions,
                "transcript" => set.Transcript,
                _ => null,
            }
        ) ?? throw Missing();
        return new(asset.Bytes, asset.Asset.MimeType);
    }

    internal static VideoResource Resource(MediaAsset asset) =>
        new(
            asset.Id,
            asset.Status.ToString(),
            true,
            asset.RightsConfirmedAt,
            asset.LicenseCode,
            asset.LicenseEvidence,
            asset.Attribution,
            "en",
            null
        );

    internal static MediaAssetView View(MediaAsset a) =>
        new(
            a.Id,
            a.MimeType,
            a.ByteLength,
            a.Status.ToString(),
            a.Revision,
            a.Attribution
        );

    internal async Task<MediaBytes> ReadQuizAudioAsync(
        string payload,
        string? rubric,
        string schema,
        string questionId,
        CancellationToken ct
    )
    {
        if (
            schema != QuizExercise.Version
            || rubric is null
            || questionId.Length > 64
        )
            throw Missing();
        QuizQuestion? question;
        try
        {
            question = QuizExercise
                .Read(payload, rubric)
                .Prompt.Questions.SingleOrDefault(row => row.Id == questionId);
        }
        catch (Exception ex)
            when (ex is DomainException or System.Text.Json.JsonException)
        {
            throw Missing();
        }
        if (question?.AudioAssetId is not Guid id)
            throw Missing();
        var audio = await ReadyAsync(id, "audio", ct) ?? throw Missing();
        return new(audio.Bytes, audio.Asset.MimeType);
    }
}
