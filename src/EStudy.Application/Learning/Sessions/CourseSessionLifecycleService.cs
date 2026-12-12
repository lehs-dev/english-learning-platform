using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Learning;

public sealed class CourseSessionLifecycleService(
    CourseSessionAccess sessionAccess,
    IUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    public async Task<SessionDto> GetAsync(
        Actor actor,
        Guid sessionId,
        CancellationToken ct
    )
    {
        return await sessionAccess.ObserveAsync(
            await sessionAccess.RequireOwnedAsync(actor, sessionId, ct),
            ct
        );
    }

    public Task<SessionDto> PauseAsync(
        Actor actor,
        Guid sessionId,
        Guid revision,
        CancellationToken ct
    ) => TransitionAsync(actor, sessionId, revision, false, ct);

    public Task<SessionDto> ResumeAsync(
        Actor actor,
        Guid sessionId,
        Guid revision,
        CancellationToken ct
    ) => TransitionAsync(actor, sessionId, revision, true, ct);

    private async Task<SessionDto> TransitionAsync(
        Actor actor,
        Guid sessionId,
        Guid revision,
        bool resume,
        CancellationToken ct
    )
    {
        var session = await sessionAccess.RequireOwnedAsync(
            actor,
            sessionId,
            ct
        );
        if (!session.IsOpen)
            throw new UseCaseException(
                409,
                "learning.session_not_open",
                "Only an open session can change state."
            );
        if (revision == Guid.Empty)
            throw new UseCaseException(
                400,
                "learning.invalid_revision",
                "Session revision is required."
            );
        if (session.Revision != revision)
            throw new UseCaseException(
                409,
                "learning.session_concurrent_update",
                "Refresh the session and retry."
            );
        var now = clock.GetUtcNow();
        var changed = resume
            ? session.Resume(now, Guid.NewGuid())
            : session.Pause(now, Guid.NewGuid());
        if (changed)
            await unitOfWork.CommitAsync(ct);
        return SessionDto.FromSession(session);
    }
}
