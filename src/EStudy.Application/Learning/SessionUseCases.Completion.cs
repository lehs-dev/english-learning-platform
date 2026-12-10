using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ILessonCompletionUnitOfWork
{
    Task CommitAsync(Guid learnerId, Session completed, ObservedStudyInterval? interval, CancellationToken ct);
}

public sealed record CompletionExerciseResultDto(Guid ExerciseId, bool Correct, int EarnedPoints, int MaxPoints, string? Feedback);

public sealed record CompletionResultDto(Guid SessionId, Guid EnrollmentId, Guid CourseVersionId, Guid LessonId,
    string LessonTitle, string Mode, string Status, DateTimeOffset CompletedAt, decimal EffectivePassThreshold,
    decimal EarnedPoints, decimal MaxPoints, decimal? ScorePercent, bool? Passed,
    IReadOnlyList<CompletionExerciseResultDto> FinalAttempts, bool Perfect)
{
    public static CompletionResultDto FromSession(Session session, bool includeFeedback = true)
    {
        var result = session.Completion
            ?? throw new UseCaseException(404, "learning.result_not_found", "A completed result is not available.");
        var attempts = session.Activities.Where(a => a.ExerciseId.HasValue)
            .Select(a => session.LatestValidAttempt(a.ExerciseId!.Value))
            .OfType<AnswerSubmission>()
            .Select(a => new CompletionExerciseResultDto(a.ExerciseId, a.IsCorrect, session.EffectiveEarnedPoints(a), a.MaxPoints, includeFeedback ? a.Feedback : null))
            .ToArray();
        return new(session.Id, session.EnrollmentId, session.CourseVersionId, session.LessonId,
            session.LessonTitle, session.Mode.ToString(), session.Status.ToString(), session.CompletedAt!.Value,
            session.EffectivePassThreshold, result.EarnedPoints, result.MaxPoints, result.ScorePercent, result.Passed, attempts,
            session.IsPerfect);
    }
}

public sealed partial class SessionUseCases
{
    public async Task<SessionDto> AcknowledgeInstructionAsync(Actor actor, Guid sessionId, Guid blockId,
        Guid revision, string requestKey, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct);
        var key = ValidateLearningCommand(revision, requestKey);
        try
        {
            if (session.HasAcknowledgmentReplay(blockId, revision, key)) return ToDto(session);
            session.ValidateAcknowledgment(blockId, revision);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct);
            var lastActivity = session.LastActivityAt;
            session.AcknowledgeInstruction(blockId, revision, key, Guid.NewGuid(), now);
            await studyActivity.CommitAsync(actor.Id, session, ObservedBetween(lastActivity, now), now, ct);
            return ToDto(session);
        }
        catch (DomainException ex) { throw MapCompletionError(ex); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_concurrent_update")
        {
            var committed = await GetOwnedAsync(actor, sessionId, ct);
            try
            {
                if (committed.HasAcknowledgmentReplay(blockId, revision, key)) return ToDto(committed);
            }
            catch (DomainException conflict) { throw MapCompletionError(conflict); }
            throw;
        }
    }

    public async Task<CompletionResultDto> CompleteAsync(Actor actor, Guid sessionId, Guid revision,
        string requestKey, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct);
        var key = ValidateLearningCommand(revision, requestKey);
        try
        {
            if (session.HasCompletionReplay(revision, key)) return CompletionResultDto.FromSession(session);
            session.ValidateCompletion(revision);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct);
            var lastActivity = session.LastActivityAt;
            session.Complete(revision, key, Guid.NewGuid(), now);
            await completionUnitOfWork.CommitAsync(actor.Id, session, ObservedBetween(lastActivity, now), ct);
            return CompletionResultDto.FromSession(session);
        }
        catch (DomainException ex) { throw MapCompletionError(ex); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_concurrent_update")
        {
            var committed = await GetOwnedAsync(actor, sessionId, ct);
            try
            {
                if (committed.HasCompletionReplay(revision, key)) return CompletionResultDto.FromSession(committed);
            }
            catch (DomainException conflict) { throw MapCompletionError(conflict); }
            throw;
        }
    }

    public async Task<CompletionResultDto> GetResultAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct, resultOnly: true);
        return CompletionResultDto.FromSession(session, !await access.IsBlockedAsync(session.CourseVersionId, ct));
    }

    private static string ValidateLearningCommand(Guid revision, string requestKey)
    {
        if (revision == Guid.Empty)
            throw new UseCaseException(400, "learning.invalid_revision", "Session revision is required.");
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Trim().Length > 64)
            throw new UseCaseException(400, "learning.invalid_request_key", "A request key is required.");
        return requestKey.Trim();
    }

    private static UseCaseException MapCompletionError(DomainException ex) => new(
        ex.Code == "learning.instruction_not_in_snapshot" ? 404 : 409, ex.Code, ex.Message);
}
