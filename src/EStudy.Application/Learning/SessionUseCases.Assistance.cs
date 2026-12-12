using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionAssistanceDto(Guid ExerciseId, string Kind, Guid Revision, DateTimeOffset OccurredAt,
    IReadOnlyList<string> Content)
{
    internal static SessionAssistanceDto From(Session session, SessionAssistance assistance)
    {
        var activity = session.Activities.Single(a => a.ExerciseId == assistance.ExerciseId);
        return new(assistance.ExerciseId, assistance.Kind.ToString(), assistance.ResultRevision, assistance.OccurredAt,
            GetContent(activity, assistance.Kind));
    }

    internal static IReadOnlyList<string> GetContent(SessionActivity activity, AssistanceKind kind) =>
        kind == AssistanceKind.Hint
            ? [activity.Hint!]
            : ExerciseEvaluator.RevealAnswer(activity.EvaluatorVersion!, activity.Payload, activity.AnswerJson!);
}

public sealed partial class SessionUseCases
{
    public Task<SessionAssistanceDto> RequestHintAsync(Actor actor, Guid sessionId, Guid exerciseId,
        Guid revision, string requestKey, CancellationToken ct) =>
        UseAssistanceAsync(actor, sessionId, exerciseId, AssistanceKind.Hint, revision, requestKey, ct);

    public Task<SessionAssistanceDto> RevealAnswerAsync(Actor actor, Guid sessionId, Guid exerciseId,
        Guid revision, string requestKey, CancellationToken ct) =>
        UseAssistanceAsync(actor, sessionId, exerciseId, AssistanceKind.Reveal, revision, requestKey, ct);

    private async Task<SessionAssistanceDto> UseAssistanceAsync(Actor actor, Guid sessionId, Guid exerciseId,
        AssistanceKind kind, Guid revision, string requestKey, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct);
        var key = ValidateLearningCommand(revision, requestKey);
        var now = clock.GetUtcNow();
        try
        {
            var prior = session.FindAssistanceReplay(exerciseId, kind, revision, key);
            if (prior is not null)
            {
                await SessionIdleGuard.ObserveAsync(session, now, unitOfWork, ct);
                return SessionAssistanceDto.From(session, prior);
            }

            session.ValidateAssistance(exerciseId, kind, revision);
            await SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct);
            var lastActivity = session.LastActivityAt;
            var assistance = session.UseAssistance(exerciseId, kind, revision, key, Guid.NewGuid(), now);
            await studyActivity.CommitAsync(actor.Id, session, ObservedBetween(lastActivity, now), now, ct);
            return SessionAssistanceDto.From(session, assistance);
        }
        catch (DomainException ex) { throw MapAssistanceError(ex); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_concurrent_update")
        {
            var committed = await GetOwnedAsync(actor, sessionId, ct);
            try
            {
                var prior = committed.FindAssistanceReplay(exerciseId, kind, revision, key);
                if (prior is not null)
                    return SessionAssistanceDto.From(committed, prior);
            }
            catch (DomainException conflict) { throw MapAssistanceError(conflict); }
            throw;
        }
    }

    private static UseCaseException MapAssistanceError(DomainException ex) => new(
        ex.Code switch
        {
            "learning.exercise_not_in_snapshot" => 404,
            "learning.invalid_assistance_kind" or "learning.invalid_id" or "learning.invalid_request_key" => 400,
            _ => 409
        }, ex.Code, ex.Message);
}
