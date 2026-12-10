using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Learning;

// Read projection of the UC-21 asset, not a second aggregate or an ingest policy.
// The adapter obtains these facts from the current authorized attachment.
public sealed record VideoResource(Guid AssetId, string Status, bool RightsApproved,
    DateTimeOffset? RightsConfirmedAt, string? LicenseCode, string? LicenseEvidence,
    string? Attribution, string? LanguageCode, string? Accent);

public sealed record VideoReadSnapshot(Guid CourseVersionId, Guid LessonId, Guid BlockId,
    VideoResource? Video, VideoResource? Captions, VideoResource? Transcript, string? TranscriptText, string Kind = "video");

public interface IVideoPlaybackSource
{
    // Null means no authorized video block. Recheck current account, enrollment,
    // version access (including takedown), block membership and immutable asset slots.
    // Never return a public bucket URL. The current adapter is Development-only.
    Task<VideoReadSnapshot?> ReadAuthorizedAsync(Guid actorId, Guid sessionId, Guid enrollmentId,
        Guid courseVersionId, Guid lessonId, Guid blockId, CancellationToken ct);
}

public sealed record VideoPlaybackDto(string State, Guid SessionId, Guid BlockId,
    string? LanguageCode = null, string? Accent = null, string? LicenseCode = null,
    string? Attribution = null, string? CaptionAttribution = null,
    string? TranscriptAttribution = null, string? Transcript = null,
    string? VideoUrl = null, string? CaptionsUrl = null, string Kind = "video");

public sealed record VideoSessionPin(Guid Id, Guid EnrollmentId, Guid CourseVersionId, Guid LessonId, string Status);

// A separate narrow media read port avoids restoring the obsolete full-session query.
public interface IVideoSessionQueries
{
    Task<VideoSessionPin?> GetAsync(Guid sessionId, Guid actorId, CancellationToken ct);
}

public sealed class VideoPlaybackUseCase(IVideoSessionQueries sessions, IVideoPlaybackSource source)
{
    // The Development media endpoint invokes this projection inside its read transaction.
    public async Task<VideoPlaybackDto> GetAsync(Actor? actor, Guid sessionId, Guid blockId,
        CancellationToken ct)
    {
        if (actor is null || actor.Id == Guid.Empty)
            throw new UseCaseException(401, "access.unauthenticated", "Sign in required.");
        if (sessionId == Guid.Empty || blockId == Guid.Empty)
            throw NotFound();
        var session = await sessions.GetAsync(sessionId, actor.Id, ct);
        // Restrict this initial contract to an open learning session; history
        // and preview require their own access decision before they are enabled.
        if (session is null || session.Id != sessionId ||
            session.Status is not ("Active" or "Paused"))
            throw NotFound();
        var snapshot = await source.ReadAuthorizedAsync(actor.Id, session.Id, session.EnrollmentId,
            session.CourseVersionId, session.LessonId, blockId, ct);
        if (snapshot is null || snapshot.CourseVersionId != session.CourseVersionId ||
            snapshot.LessonId != session.LessonId || snapshot.BlockId != blockId)
            throw NotFound();

        // Initial conservative slice requires same-language captions and a transcript.
        // Missing/quarantined/unknown/unapproved resources never yield playable URLs.
        var video = snapshot.Video;
        var captions = snapshot.Captions;
        var transcript = snapshot.Transcript;
        if (video is null || captions is null || transcript is null ||
            !IsReady(video) || !IsReady(captions) || !IsReady(transcript) ||
            !string.Equals(video.LanguageCode, captions.LanguageCode, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(video.LanguageCode, transcript.LanguageCode, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(snapshot.TranscriptText))
            return new VideoPlaybackDto("Unavailable", sessionId, blockId);

        // Same-origin media endpoints. Every GET, including Range and captions,
        // repeats current authorization, rights and byte-integrity checks.
        var path = $"/api/v1/sessions/{sessionId:D}/video/{blockId:D}";
        return new VideoPlaybackDto("Ready", sessionId, blockId, video.LanguageCode,
            video.Accent, video.LicenseCode, video.Attribution, captions.Attribution,
            transcript.Attribution, snapshot.TranscriptText, path + "/content", path + "/captions", snapshot.Kind);
    }

    private static bool IsReady(VideoResource resource) =>
        resource.AssetId != Guid.Empty && resource.Status == "Ready" &&
        resource.RightsApproved && resource.RightsConfirmedAt is not null &&
        !string.IsNullOrWhiteSpace(resource.LicenseCode) &&
        !string.IsNullOrWhiteSpace(resource.LicenseEvidence) &&
        !string.IsNullOrWhiteSpace(resource.Attribution) &&
        !string.IsNullOrWhiteSpace(resource.LanguageCode);

    private static UseCaseException NotFound() =>
        new(404, "content.not_found", "Content not found.");
}
