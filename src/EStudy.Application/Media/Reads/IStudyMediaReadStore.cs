using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Media;

namespace EStudy.Application.Media;

public interface IStudyMediaReadStore
{
    Task<bool> ContentBlockExistsAsync(Guid blockId, CancellationToken ct);
    Task<bool> IsVersionBlockedAsync(Guid versionId, CancellationToken ct);
    Task<VideoSessionPin?> ReadSessionPinAsync(
        Guid sessionId,
        Guid actorId,
        bool includeCompleted,
        CancellationToken ct
    );
    Task<FrozenQuizMedia?> ReadSessionQuizAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    );
    Task<bool> CanReadPublishedAsync(Guid versionId, CancellationToken ct);
    Task<string?> ReadSessionInstructionAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    );
    Task<bool> HasInstructionBlockAsync(
        Guid blockId,
        Guid lessonId,
        CancellationToken ct
    );
    Task<bool> HasLessonAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    );
    Task<VideoAttachment?> ReadAttachmentAsync(
        Guid blockId,
        CancellationToken ct
    );
}
