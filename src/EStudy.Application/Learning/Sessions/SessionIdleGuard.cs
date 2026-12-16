using EStudy.Application.Common;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

// Call after onboarding, ownership and version access policy checks.
// This must run before any pending attempt/completion changes are made.
public static class SessionIdleGuard
{
    public static async Task ObserveAsync(
        Session session,
        DateTimeOffset now,
        IUnitOfWork unitOfWork,
        CancellationToken ct
    )
    {
        if (session.AutoPauseIfIdle(now, Guid.NewGuid()))
            await unitOfWork.CommitAsync(ct);
    }

    public static async Task RequireActiveAsync(
        Session session,
        DateTimeOffset now,
        IUnitOfWork unitOfWork,
        CancellationToken ct
    )
    {
        await ObserveAsync(session, now, unitOfWork, ct);
        if (session.Status == SessionStatus.Paused)
            throw new UseCaseException(
                409,
                "learning.session_paused",
                "Resume the session before continuing."
            );
        if (session.Status != SessionStatus.Active)
            throw new UseCaseException(
                409,
                "learning.session_not_open",
                "Only an active session can change."
            );
    }
}
