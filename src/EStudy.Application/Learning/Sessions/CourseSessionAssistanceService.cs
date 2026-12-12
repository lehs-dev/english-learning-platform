using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.CourseSessionCommandPolicy;

namespace EStudy.Application.Learning;

public sealed class CourseSessionAssistanceService(
    CourseSessionAccess sessionAccess,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IStudyActivityCommit studyActivity
)
{
    public Task<SessionAssistanceDto> RequestHintAsync(
        Actor actor,
        Guid sessionId,
        Guid exerciseId,
        Guid revision,
        string requestKey,
        CancellationToken ct
    ) =>
        UseAssistanceAsync(
            actor,
            sessionId,
            exerciseId,
            AssistanceKind.Hint,
            revision,
            requestKey,
            ct
        );

    public Task<SessionAssistanceDto> RevealAnswerAsync(
        Actor actor,
        Guid sessionId,
        Guid exerciseId,
        Guid revision,
        string requestKey,
        CancellationToken ct
    ) =>
        UseAssistanceAsync(
            actor,
            sessionId,
            exerciseId,
            AssistanceKind.Reveal,
            revision,
            requestKey,
            ct
        );

    private async Task<SessionAssistanceDto> UseAssistanceAsync(
        Actor actor,
        Guid sessionId,
        Guid exerciseId,
        AssistanceKind kind,
        Guid revision,
        string requestKey,
        CancellationToken ct
    )
    {
        var session = await sessionAccess.RequireOwnedAsync(
            actor,
            sessionId,
            ct
        );
        var key = ValidateLearningCommand(revision, requestKey);
        var now = clock.GetUtcNow();
        try
        {
            var prior = session.FindAssistanceReplay(
                exerciseId,
                kind,
                revision,
                key
            );
            if (prior is not null)
            {
                await SessionIdleGuard.ObserveAsync(
                    session,
                    now,
                    unitOfWork,
                    ct
                );
                return SessionAssistanceDto.From(session, prior);
            }

            session.ValidateAssistance(exerciseId, kind, revision);
            await SessionIdleGuard.RequireActiveAsync(
                session,
                now,
                unitOfWork,
                ct
            );
            var lastActivity = session.LastActivityAt;
            var assistance = session.UseAssistance(
                exerciseId,
                kind,
                revision,
                key,
                Guid.NewGuid(),
                now
            );
            await studyActivity.CommitAsync(
                actor.Id,
                session,
                ObservedBetween(lastActivity, now),
                now,
                ct
            );
            return SessionAssistanceDto.From(session, assistance);
        }
        catch (DomainException ex)
        {
            throw MapAssistanceError(ex);
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.session_concurrent_update")
        {
            var committed = await sessionAccess.RequireOwnedAsync(
                actor,
                sessionId,
                ct
            );
            try
            {
                var prior = committed.FindAssistanceReplay(
                    exerciseId,
                    kind,
                    revision,
                    key
                );
                if (prior is not null)
                    return SessionAssistanceDto.From(committed, prior);
            }
            catch (DomainException conflict)
            {
                throw MapAssistanceError(conflict);
            }
            throw;
        }
    }

    private static UseCaseException MapAssistanceError(DomainException ex) =>
        new(
            ex.Code switch
            {
                "learning.exercise_not_in_snapshot" => 404,
                "learning.invalid_assistance_kind"
                or "learning.invalid_id"
                or "learning.invalid_request_key" => 400,
                _ => 409,
            },
            ex.Code,
            ex.Message
        );
}
