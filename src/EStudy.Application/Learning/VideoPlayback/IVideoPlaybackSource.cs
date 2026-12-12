namespace EStudy.Application.Learning;

public interface IVideoPlaybackSource
{
    // Null means no authorized video block. Recheck current account, enrollment,
    // version access (including takedown), block membership and immutable asset slots.
    // Never return a public bucket URL. The current adapter is Development-only.
    Task<VideoReadSnapshot?> ReadAuthorizedAsync(
        Guid actorId,
        Guid sessionId,
        Guid enrollmentId,
        Guid courseVersionId,
        Guid lessonId,
        Guid blockId,
        CancellationToken ct
    );
}
