using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.CourseSessionCommandPolicy;

namespace EStudy.Application.Learning;

public sealed class CourseSessionCompletionService(
    CourseSessionAccess sessionAccess,
    CourseVersionAccess access,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LessonCompletionService completion,
    IStudyActivityCommit studyActivity
)
{
    public async Task<SessionDto> AcknowledgeInstructionAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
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
        try
        {
            if (session.HasAcknowledgmentReplay(blockId, revision, key))
                return SessionDto.FromSession(session);
            session.ValidateAcknowledgment(blockId, revision);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(
                session,
                now,
                unitOfWork,
                ct
            );
            var lastActivity = session.LastActivityAt;
            session.AcknowledgeInstruction(
                blockId,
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
            return SessionDto.FromSession(session);
        }
        catch (DomainException ex)
        {
            throw MapCompletionError(ex);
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
                if (committed.HasAcknowledgmentReplay(blockId, revision, key))
                    return SessionDto.FromSession(committed);
            }
            catch (DomainException conflict)
            {
                throw MapCompletionError(conflict);
            }
            throw;
        }
    }

    public async Task<CompletionResultDto> CompleteAsync(
        Actor actor,
        Guid sessionId,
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
        try
        {
            if (session.HasCompletionReplay(revision, key))
                return await ReadCompletionAsync(actor.Id, session, true, ct);
            session.ValidateCompletion(revision);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(
                session,
                now,
                unitOfWork,
                ct
            );
            var lastActivity = session.LastActivityAt;
            session.Complete(revision, key, Guid.NewGuid(), now);
            await completion.CommitAsync(
                actor.Id,
                session,
                ObservedBetween(lastActivity, now),
                ct
            );
            return await ReadCompletionAsync(actor.Id, session, true, ct);
        }
        catch (DomainException ex)
        {
            throw MapCompletionError(ex);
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
                if (committed.HasCompletionReplay(revision, key))
                    return await ReadCompletionAsync(
                        actor.Id,
                        committed,
                        true,
                        ct
                    );
            }
            catch (DomainException conflict)
            {
                throw MapCompletionError(conflict);
            }
            throw;
        }
    }

    public async Task<CompletionResultDto> GetResultAsync(
        Actor actor,
        Guid sessionId,
        CancellationToken ct
    )
    {
        var session = await sessionAccess.RequireOwnedAsync(
            actor,
            sessionId,
            ct,
            resultOnly: true
        );
        return await ReadCompletionAsync(
            actor.Id,
            session,
            !await access.IsBlockedAsync(session.CourseVersionId, ct),
            ct
        );
    }

    private async Task<CompletionResultDto> ReadCompletionAsync(
        Guid learnerId,
        Session session,
        bool includeFeedback,
        CancellationToken ct
    ) =>
        CompletionResultDto.FromSession(session, includeFeedback) with
        {
            XpAwards = await completion.ReadXpAsync(learnerId, session.Id, ct),
        };

    private static UseCaseException MapCompletionError(DomainException ex) =>
        new(
            ex.Code == "learning.instruction_not_in_snapshot" ? 404 : 409,
            ex.Code,
            ex.Message
        );
}
