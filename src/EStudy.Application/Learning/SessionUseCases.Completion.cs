using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ILessonCompletionUnitOfWork
{
    Task CommitAsync(Guid learnerId, Session completed, ObservedStudyInterval? interval, CancellationToken ct);
    Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(Guid learnerId, Guid sessionId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CompletionXpDto>>([]);
}

public sealed record CompletionXpDto(string Kind, int Delta);

public sealed record CompletionExerciseResultDto(Guid ExerciseId, bool Correct, int EarnedPoints, int MaxPoints, string? Feedback,
    IReadOnlyList<string>? SubmittedAnswers = null, IReadOnlyList<string>? ReferenceAnswers = null,
    IReadOnlyList<QuizReview>? QuizReview = null, TypingComparisonDto? TypingComparison = null);
public sealed record TypingComparisonDto(string Submitted, string Reference);

public sealed record CompletionResultDto(Guid SessionId, Guid EnrollmentId, Guid CourseVersionId, Guid LessonId,
    string LessonTitle, string Mode, string Status, DateTimeOffset CompletedAt, decimal EffectivePassThreshold,
    decimal EarnedPoints, decimal MaxPoints, decimal? ScorePercent, bool? Passed,
    IReadOnlyList<CompletionExerciseResultDto> FinalAttempts, bool Perfect, IReadOnlyList<CompletionXpDto>? XpAwards = null,
    bool IsCourseLesson = false, IReadOnlyList<AnswerResultDto>? QuizAttempts = null)
{
    public static CompletionResultDto FromSession(Session session, bool includeFeedback = true)
    {
        var result = session.Completion
            ?? throw new UseCaseException(404, "learning.result_not_found", "A completed result is not available.");
        var attempts = new List<CompletionExerciseResultDto>();
        foreach (var activity in session.Activities)
        {
            if (activity.ExerciseId is not Guid id || session.LatestValidAttempt(id) is not { } attempt)
                continue;
            if (attempt.EvaluatorVersion == QuizExercise.Version)
            {
                var review = includeFeedback ? ExerciseEvaluator.ReviewQuiz(activity.Payload, activity.AnswerJson!, attempt.ResponseJson) : null;
                attempts.Add(new(id, attempt.IsCorrect, session.EffectiveEarnedPoints(attempt), attempt.MaxPoints, null, QuizReview: review));
                continue;
            }
            var references = includeFeedback && activity.EvaluatorVersion is { } evaluator && activity.AnswerJson is { } rubric
                ? ExerciseEvaluator.RevealAnswer(evaluator, activity.Payload, rubric) : null;
            var submitted = includeFeedback ? ReadSubmission(attempt, activity) : null;
            var comparison = attempt.EvaluatorVersion is "typing/1" or "typing/2" && submitted is { Count: 1 } && references is { Count: 1 }
                ? new TypingComparisonDto(ExerciseEvaluator.NormalizeTypingComparison(attempt.EvaluatorVersion, submitted[0]),
                    ExerciseEvaluator.NormalizeTypingComparison(attempt.EvaluatorVersion, references[0]))
                : null;
            attempts.Add(new(id, attempt.IsCorrect, session.EffectiveEarnedPoints(attempt), attempt.MaxPoints,
                includeFeedback ? attempt.Feedback : null, submitted, references, TypingComparison: comparison));
        }
        return new(session.Id, session.EnrollmentId, session.CourseVersionId, session.LessonId,
            session.LessonTitle, session.Mode.ToString(), session.Status.ToString(), session.CompletedAt!.Value,
            session.EffectivePassThreshold, result.EarnedPoints, result.MaxPoints, result.ScorePercent, result.Passed, attempts,
            session.IsPerfect, IsCourseLesson: session.IsCourseLesson,
            QuizAttempts: session.IsCourseLesson && includeFeedback ? AnswerResultDto.QuizHistory(session) : null);
    }

    private static IReadOnlyList<string> ReadSubmission(AnswerSubmission attempt, SessionActivity activity)
    {
        using var response = JsonDocument.Parse(attempt.ResponseJson);
        if (response.RootElement.TryGetProperty("text", out var text))
            return [text.GetString()!];
        if (response.RootElement.TryGetProperty("answers", out var blanks))
            return blanks.EnumerateArray().Select(answer => answer.GetString()!).ToArray();

        var selected = response.RootElement.GetProperty("selectedOptionIds").EnumerateArray()
            .Select(answer => answer.GetString()!).ToHashSet(StringComparer.Ordinal);
        using var prompt = JsonDocument.Parse(activity.Payload);
        return prompt.RootElement.GetProperty("options").EnumerateArray()
            .Where(option => selected.Contains(option.GetProperty("id").GetString()!))
            .Select(option => option.GetProperty("text").GetString()!).ToArray();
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
            if (session.HasAcknowledgmentReplay(blockId, revision, key))
                return ToDto(session);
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
                if (committed.HasAcknowledgmentReplay(blockId, revision, key))
                    return ToDto(committed);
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
            if (session.HasCompletionReplay(revision, key))
                return await ReadCompletionAsync(actor.Id, session, true, ct);
            session.ValidateCompletion(revision);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct);
            var lastActivity = session.LastActivityAt;
            session.Complete(revision, key, Guid.NewGuid(), now);
            await completionUnitOfWork.CommitAsync(actor.Id, session, ObservedBetween(lastActivity, now), ct);
            return await ReadCompletionAsync(actor.Id, session, true, ct);
        }
        catch (DomainException ex) { throw MapCompletionError(ex); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_concurrent_update")
        {
            var committed = await GetOwnedAsync(actor, sessionId, ct);
            try
            {
                if (committed.HasCompletionReplay(revision, key))
                    return await ReadCompletionAsync(actor.Id, committed, true, ct);
            }
            catch (DomainException conflict) { throw MapCompletionError(conflict); }
            throw;
        }
    }

    public async Task<CompletionResultDto> GetResultAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct, resultOnly: true);
        return await ReadCompletionAsync(actor.Id, session, !await access.IsBlockedAsync(session.CourseVersionId, ct), ct);
    }

    private async Task<CompletionResultDto> ReadCompletionAsync(Guid learnerId, Session session, bool includeFeedback, CancellationToken ct) =>
        CompletionResultDto.FromSession(session, includeFeedback) with
        {
            XpAwards = await completionUnitOfWork.ReadXpAsync(learnerId, session.Id, ct)
        };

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
