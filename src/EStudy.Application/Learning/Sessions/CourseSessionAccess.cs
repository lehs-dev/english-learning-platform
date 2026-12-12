using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed class CourseSessionAccess(
    ISessionRepository repository,
    ISessionQueries queries,
    LearnerOnboardingService onboarding,
    CourseVersionAccess access,
    IUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    internal async Task<Session> RequireOwnedAsync(
        Actor actor,
        Guid sessionId,
        CancellationToken ct,
        bool resultOnly = false
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var versionId =
            sessionId == Guid.Empty
                ? null
                : await queries.FindOwnedVersionIdAsync(
                    sessionId,
                    actor.Id,
                    ct
                );
        if (versionId is not { } ownedVersionId)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Session not found."
            );
        if (!resultOnly)
            await access.RequireAsync(ownedVersionId, ct);
        return await repository.FindByIdAsync(sessionId, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Session not found."
            );
    }

    internal async Task<SessionDto> ObserveAsync(
        Session session,
        CancellationToken ct
    )
    {
        await access.RequireAsync(session.CourseVersionId, ct);
        await SessionIdleGuard.ObserveAsync(
            session,
            clock.GetUtcNow(),
            unitOfWork,
            ct
        );
        return SessionDto.FromSession(session);
    }
}
