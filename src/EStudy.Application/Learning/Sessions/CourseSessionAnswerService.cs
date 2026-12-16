using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.CourseSessionCommandPolicy;

namespace EStudy.Application.Learning;

public sealed class CourseSessionAnswerService(
    CourseSessionAccess sessionAccess,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IStudyActivityCommit studyActivity
)
{
    public async Task<AnswerResultDto> SubmitAnswerAsync(
        Actor actor,
        Guid sessionId,
        Guid exerciseId,
        Guid revision,
        string requestKey,
        JsonElement answer,
        CancellationToken ct
    )
    {
        // Owner/onboarding before replay or any rubric/attempt disclosure.
        var session = await sessionAccess.RequireOwnedAsync(
            actor,
            sessionId,
            ct
        );
        if (exerciseId == Guid.Empty || revision == Guid.Empty)
            throw new UseCaseException(
                400,
                "learning.invalid_revision",
                "Exercise and revision are required."
            );
        var key = RequireRequestKey(requestKey);
        var (responseJson, hash) = EncodeAnswer(exerciseId, revision, answer);

        SubmitAnswerOutcome outcome;
        try
        {
            var prior = session.FindAnswerReplay(key, hash);
            if (prior is not null)
                return AnswerResultDto.FromSession(session, prior);
            // Validate request without staging changes. A malformed submission
            // does not even consume an idle transition or a request key.
            var validated = session.ValidateAnswerForSubmission(
                exerciseId,
                revision,
                responseJson
            );
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(
                session,
                now,
                unitOfWork,
                ct
            );
            var lastActivity = session.LastActivityAt;
            outcome = session.SubmitAnswer(
                validated,
                key,
                hash,
                Guid.NewGuid(),
                Guid.NewGuid(),
                now
            );
            if (outcome.Replayed)
                return AnswerResultDto.FromSession(
                    session,
                    outcome.Submission!
                );
            await studyActivity.CommitAsync(
                actor.Id,
                session,
                ObservedBetween(lastActivity, now),
                now,
                ct
            );
        }
        catch (DomainException ex)
        {
            throw MapSubmissionError(ex);
        }
        catch (UseCaseException ex)
            when (ex.Code
                    is "learning.session_concurrent_update"
                        or "learning.answer_concurrent_update"
            )
        {
            return await ReplayCommittedAsync(actor, sessionId, key, hash, ct);
        }
        if (outcome.IdlePaused)
            throw new UseCaseException(
                409,
                "learning.session_paused",
                "Resume the session before answering."
            );
        return AnswerResultDto.FromSession(session, outcome.Submission!);
    }

    private static (string ResponseJson, string Hash) EncodeAnswer(
        Guid exerciseId,
        Guid revision,
        JsonElement answer
    )
    {
        if (answer.ValueKind == JsonValueKind.Undefined)
            throw new UseCaseException(
                400,
                "learning.invalid_answer",
                "An answer is required."
            );
        try
        {
            // Fingerprint the transport payload (not normalized grading text).
            // JSON whitespace and escape spelling are not part of the intent.
            var responseJson = JsonSerializer.Serialize(answer);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(
                new
                {
                    exerciseId,
                    revision,
                    answer,
                }
            );
            return (
                responseJson,
                Convert.ToHexStringLower(SHA256.HashData(bytes))
            );
        }
        catch (Exception ex)
            when (ex
                    is JsonException
                        or ArgumentException
                        or InvalidOperationException
            )
        {
            throw new UseCaseException(
                400,
                "learning.invalid_answer",
                "Answer is invalid JSON."
            );
        }
    }

    private async Task<AnswerResultDto> ReplayCommittedAsync(
        Actor actor,
        Guid sessionId,
        string key,
        string hash,
        CancellationToken ct
    )
    {
        // Same key races replay the committed winner; different keys remain stale.
        var committed = await sessionAccess.RequireOwnedAsync(
            actor,
            sessionId,
            ct
        );
        AnswerSubmission? prior;
        try
        {
            prior = committed.FindAnswerReplay(key, hash);
        }
        catch (DomainException conflict)
        {
            throw MapSubmissionError(conflict);
        }
        if (prior is not null)
            return AnswerResultDto.FromSession(committed, prior);
        throw new UseCaseException(
            409,
            "learning.session_concurrent_update",
            "Refresh the session and retry."
        );
    }

    private static UseCaseException MapSubmissionError(DomainException ex) =>
        new(
            ex.Code switch
            {
                "learning.conflicting_request"
                or "learning.session_paused"
                or "learning.session_not_open"
                or "learning.session_concurrent_update"
                or "learning.test_attempt_finalized" => 409,
                "learning.exercise_not_in_snapshot" => 404,
                "content.invalid_exercise"
                or "learning.unsupported_evaluator" => 409,
                _ => 400,
            },
            ex.Code,
            ex.Message
        );
}
