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

public sealed class SessionMediaService(
    StudyMediaPolicy policy,
    IMediaSessionIdentity sessionIdentity,
    IIdentityAccess identity,
    ICoursePublications publications,
    IStudyMediaUnitOfWork unitOfWork,
    IStudyMediaReadStore reads,
    StudyMediaReadAccess access,
    MediaPlaybackSource source,
    VideoPlaybackService playback
)
{
    public async Task<MediaBytes> SessionQuizAudioAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await unitOfWork.BeginAsync(ct);
        var current = await RequireCurrentLearnerAsync(actor, ct);
        var pin = await reads.ReadSessionPinAsync(
            sessionId,
            current.Id,
            true,
            ct
        ) ?? throw Missing();
        var courseId = await publications.FindCourseIdAsync(
            pin.CourseVersionId,
            ct
        ) ?? throw Missing();
        await unitOfWork.AcquirePublicationAsync(
            courseId,
            PublicationLock.Shared,
            ct
        );
        if (!await reads.CanReadPublishedAsync(pin.CourseVersionId, ct))
            throw Missing();
        var frozen = await reads.ReadSessionQuizAsync(sessionId, blockId, ct)
            ?? throw Missing();
        var result = await access.ReadQuizAudioAsync(
            frozen.Payload,
            frozen.AnswerJson,
            frozen.SchemaVersion,
            questionId,
            ct
        );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<VideoPlaybackDto> PlaybackAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    )
    {
        var result = await ReadSessionAsync(
            actor,
            sessionId,
            blockId,
            null,
            ct
        );
        return result.Playback;
    }

    public async Task<MediaBytes> SessionContentAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    )
    {
        var result = await ReadSessionAsync(
            actor,
            sessionId,
            blockId,
            slot,
            ct
        );
        return result.Bytes ?? throw Missing();
    }

    private async Task<(
        VideoPlaybackDto Playback,
        MediaBytes? Bytes
    )> ReadSessionAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string? slot,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await unitOfWork.BeginAsync(ct);
        var current = await RequireCurrentLearnerAsync(actor, ct);
        var pin = await source.GetAsync(sessionId, current.Id, ct)
            ?? throw Missing();
        var course = await publications.FindCourseIdAsync(
            pin.CourseVersionId,
            ct
        ) ?? throw Missing();
        await unitOfWork.AcquirePublicationAsync(
            course,
            PublicationLock.Shared,
            ct
        );
        source.ResetBytes();
        var view = await playback.GetAsync(current, sessionId, blockId, ct);
        var bytes = slot switch
        {
            null => null,
            "content" => source.VideoBytes,
            "captions" => source.CaptionsBytes,
            _ => throw Missing(),
        };
        if (slot is not null && (view.State != "Ready" || bytes is null))
            throw Missing();
        await tx.CommitAsync(ct);
        return (view, bytes);
    }

    private async Task<Actor> RequireCurrentLearnerAsync(
        Actor caller,
        CancellationToken ct
    )
    {
        var session = sessionIdentity.ReadCurrent();
        if (
            session is null
            || session.UserId != caller.Id
            || !string.Equals(
                await sessionIdentity.ReadSecurityStampAsync(
                    session.UserId,
                    ct
                ),
                session.SecurityStamp,
                StringComparison.Ordinal
            )
        )
            throw new UseCaseException(
                401,
                "identity.invalid_session",
                "Sign in again."
            );
        var current = await identity.GetActorAsync(session.UserId, ct);
        if (current is null || current.AccountKind != "Learner")
            throw Missing();
        return current;
    }
}
