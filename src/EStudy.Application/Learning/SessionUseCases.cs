using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;

namespace EStudy.Application.Learning;

public sealed record SessionDto(
    Guid Id, Guid EnrollmentId, Guid CourseVersionId, Guid LessonId,
    string LessonTitle, string LessonInstruction, string Mode, string Status,
    int Cursor, decimal EffectivePassThreshold, string ThresholdSource,
    DateTimeOffset StartedAt, DateTimeOffset LastActivityAt,
    int? SnapshotVersion = null, int ActivityCount = 0, SessionActivityDto? CurrentActivity = null,
    SessionModeSettingsDto? ModeSettings = null, DateTimeOffset? PausedAt = null, Guid Revision = default,
    IReadOnlyList<SessionActivityDto>? Activities = null, IReadOnlyList<AnswerResultDto>? LatestAttempts = null, Guid? ScorePolicyId = null,
    IReadOnlyList<AnswerResultDto>? QuizAttempts = null, bool IsCourseLesson = false)
{
    // Shared by start, replay, resume and the owner-scoped read.
    public static SessionDto FromSession(Session session)
    {
        var legacy = session.SnapshotVersion is null;
        var current = session.Activities.SingleOrDefault(a => a.Position == session.Cursor + 1);
        var quizAttempts = session.Mode == SessionMode.Test ? null : AnswerResultDto.QuizHistory(session);
        return new SessionDto(
            session.Id, session.EnrollmentId, session.CourseVersionId, session.LessonId,
            session.LessonTitle, session.LessonInstruction, session.Mode.ToString(), session.Status.ToString(),
            session.Cursor, session.EffectivePassThreshold, session.ThresholdSource.ToString(),
            session.StartedAt, session.LastActivityAt, session.SnapshotVersion,
            legacy ? 1 : session.Activities.Count,
            legacy ? (session.Cursor == 0 ? SessionActivityDto.Legacy(session.LessonInstruction) : null)
                : current is null ? null : SessionActivityDto.FromActivity(current, session),
            session.IdleTimeoutSeconds is int idle && session.AttemptSelection is string selection
                ? new SessionModeSettingsDto(idle, selection) : null,
            session.PausedAt, session.Revision,
            legacy ? [SessionActivityDto.Legacy(session.LessonInstruction)] : session.Activities.Select(a => SessionActivityDto.FromActivity(a, session)).ToArray(),
            session.AnswerSubmissions.GroupBy(a => a.ExerciseId).Select(g =>
            {
                var attempt = g.MaxBy(a => a.AttemptNumber)!;
                return AnswerResultDto.FromSession(session, attempt, session.EffectiveEarnedPoints(attempt));
            }).ToArray(), session.ScorePolicyId, quizAttempts is { Length: > 0 } ? quizAttempts : null,
            session.IsCourseLesson);
    }
}

public sealed record ScoringPolicyPin(Guid Id, decimal PassThreshold);

public interface ISessionRepository
{
    Task<ScoringPolicyPin> ReadActiveScoringPolicyAsync(CancellationToken ct);
    Task<bool> IsAcademicTeacherAsync(Guid authorId, CancellationToken ct);
    // Open lookup is tracked: starting over abandons the session it finds.
    Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct);
    Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct);
    // The recorded answer for a request key, if that key was already used
    // for a completed start or resume. Kept apart from Sessions because a
    // resume answers with a session another key created.
    Task<SessionStartRequest?> FindRequestAsync(Guid enrollmentId, string requestKey, CancellationToken ct);
    void Add(Session session);
    void AddRequest(SessionStartRequest request);
}

public interface ISessionQueries
{
    Task<Guid?> FindOwnedVersionIdAsync(Guid sessionId, Guid userId, CancellationToken ct);
}

public sealed partial class SessionUseCases(
    ISessionRepository repository,
    ISessionQueries queries,
    IEnrollmentRepository enrollments,
    ICourseRepository courses,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LearnerOnboarding onboarding,
    ILessonCompletionUnitOfWork completionUnitOfWork,
    IStudyActivityCommit studyActivity,
    CourseVersionAccess access)
{

    // UC-06 (FR-05, BR-019–020, BR-025; P-02): start a lesson session
    // pinned to the enrollment + lesson version. A retry with the same
    // request key returns the same session; the same key with a different
    // payload is a 409. The key is recorded for a resume too, so a key
    // spent on a resume cannot later start a different lesson. An open
    // session for the same enrollment + lesson is resumed when the mode
    // matches; a different mode is a 409 unless the learner explicitly
    // starts over.
    public async Task<SessionDto> StartAsync(
        Actor actor, Guid enrollmentId, Guid lessonId, string mode, string requestKey, bool forceNew,
        CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (!TryParseMode(mode, out var sessionMode))
            throw new UseCaseException(400, "learning.invalid_mode", "Mode must be Study, Practice or Test.");
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Trim().Length > 64)
            throw new UseCaseException(400, "learning.invalid_request_key", "A request key is required.");
        var enrollment = enrollmentId == Guid.Empty
            ? null
            : await enrollments.FindByIdAsync(enrollmentId, ct);
        if (enrollment is null || enrollment.UserId != actor.Id)
            throw new UseCaseException(404, "content.not_found", "Enrollment not found.");
        await access.RequireAsync(enrollment.CourseVersionId, ct);
        var version = await courses.FindAsync(enrollment.CourseVersionId, ct);
        var lesson = version?.Lessons.SingleOrDefault(l => l.Id == lessonId);
        if (lesson is null)
            throw new UseCaseException(404, "content.not_found", "Lesson not found.");
        var key = requestKey.Trim();
        var payloadHash = ComputeHash(lessonId, sessionMode, forceNew);
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(409, "learning.conflicting_request", "The same request key was used with a different lesson, mode or restart choice.");
            var answered = await repository.FindByIdAsync(recorded.SessionId, ct);
            if (answered is not null)
                return await ObserveAsync(answered, ct);
        }
        var courseLesson = await repository.IsAcademicTeacherAsync(version!.AuthorId, ct);
        var now = clock.GetUtcNow();
        var open = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
        if (open is not null && !forceNew)
        {
            if (!courseLesson && open.Mode != sessionMode)
            {
                // UC-06 race fix: spent key wins over mode conflict.
                if (await repository.FindRequestAsync(enrollmentId, key, ct) is not null)
                    return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
                throw new UseCaseException(409, "learning.session_mode_conflict", "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?> { ["existingMode"] = open.Mode.ToString() });
            }
            open.AutoPauseIfIdle(now, Guid.NewGuid());
            repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, open.Id, payloadHash, now));
            var resolved = await CommitResolvingKeyConflict(enrollmentId, key, payloadHash, ct);
            return resolved ?? ToDto(open);
        }
        var policy = await repository.ReadActiveScoringPolicyAsync(ct);
        var threshold = lesson.PassThresholdOverride ?? version!.PassThresholdOverride ?? policy.PassThreshold;
        var source = lesson.PassThresholdOverride.HasValue ? ThresholdSource.Lesson :
            version!.PassThresholdOverride.HasValue ? ThresholdSource.Course : ThresholdSource.Global;
        var session = Session.CreateFromLesson(Guid.NewGuid(), enrollmentId, version!, lesson, sessionMode,
            key, payloadHash, threshold, source, Guid.NewGuid(), now, policy.Id, courseLesson);
        if (open is not null)
            open.Abandon(now, Guid.NewGuid());
        repository.Add(session);
        repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, session.Id, payloadHash, now));
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.session_exists")
        {
            // A concurrent start committed first. The winner is returned
            // only when its mode matches this request (P-02); a different
            // mode is a 409, the same as the sequential flow. The loser's
            // key is recorded against the winner before returning 200, so
            // retrying that key later returns the same session instead of
            // creating a new one after a restart.
            // SQL may report the open-session index before the request-key
            // index. Resolve an already committed key first, regardless of mode.
            if (await repository.FindRequestAsync(enrollmentId, key, ct) is not null)
                return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
            // A distinct explicit restart must not silently become a resume.
            if (forceNew)
                throw;
            var winner = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
            if (winner is null)
                throw;
            if (!courseLesson && winner.Mode != sessionMode)
                throw new UseCaseException(409, "learning.session_mode_conflict", "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?> { ["existingMode"] = winner.Mode.ToString() });
            winner.AutoPauseIfIdle(clock.GetUtcNow(), Guid.NewGuid());
            repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, winner.Id, payloadHash, now));
            var resolved = await CommitResolvingKeyConflict(enrollmentId, key, payloadHash, ct);
            return resolved ?? ToDto(winner);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.session_concurrent_update")
        {
            // UC-06 same-key restart can lose the old revision race.
            if (await repository.FindRequestAsync(enrollmentId, key, ct) is not null)
                return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
            throw;
        }
        return ToDto(session);
    }

    public async Task<SessionDto> GetAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        return await ObserveAsync(await GetOwnedAsync(actor, sessionId, ct), ct);
    }

    public Task<SessionDto> PauseAsync(Actor actor, Guid sessionId, Guid revision, CancellationToken ct) =>
        TransitionAsync(actor, sessionId, revision, false, ct);

    public Task<SessionDto> ResumeAsync(Actor actor, Guid sessionId, Guid revision, CancellationToken ct) =>
        TransitionAsync(actor, sessionId, revision, true, ct);

    private async Task<SessionDto> TransitionAsync(
        Actor actor, Guid sessionId, Guid revision, bool resume, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct);
        if (!session.IsOpen)
            throw new UseCaseException(409, "learning.session_not_open", "Only an open session can change state.");
        if (revision == Guid.Empty)
            throw new UseCaseException(400, "learning.invalid_revision", "Session revision is required.");
        if (session.Revision != revision)
            throw new UseCaseException(409, "learning.session_concurrent_update", "Refresh the session and retry.");
        var now = clock.GetUtcNow();
        var changed = resume ? session.Resume(now, Guid.NewGuid()) : session.Pause(now, Guid.NewGuid());
        if (changed)
            await unitOfWork.CommitAsync(ct);
        return ToDto(session);
    }

    private async Task<Session> GetOwnedAsync(Actor actor, Guid sessionId, CancellationToken ct, bool resultOnly = false)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var versionId = sessionId == Guid.Empty ? null : await queries.FindOwnedVersionIdAsync(sessionId, actor.Id, ct);
        if (versionId is not { } ownedVersionId)
            throw new UseCaseException(404, "content.not_found", "Session not found.");
        if (!resultOnly)
            await access.RequireAsync(ownedVersionId, ct);
        return await repository.FindByIdAsync(sessionId, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Session not found.");
    }

    private async Task<SessionDto> ObserveAsync(Session session, CancellationToken ct)
    {
        await access.RequireAsync(session.CourseVersionId, ct);
        await SessionIdleGuard.ObserveAsync(session, clock.GetUtcNow(), unitOfWork, ct);
        return ToDto(session);
    }


    public async Task<AnswerResultDto> SubmitAnswerAsync(Actor actor, Guid sessionId, Guid exerciseId,
        Guid revision, string requestKey, JsonElement answer, CancellationToken ct)
    {
        // Owner/onboarding before replay or any rubric/attempt disclosure.
        var session = await GetOwnedAsync(actor, sessionId, ct);
        if (exerciseId == Guid.Empty || revision == Guid.Empty)
            throw new UseCaseException(400, "learning.invalid_revision", "Exercise and revision are required.");
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Trim().Length > 64)
            throw new UseCaseException(400, "learning.invalid_request_key", "A request key is required.");
        if (answer.ValueKind == JsonValueKind.Undefined)
            throw new UseCaseException(400, "learning.invalid_answer", "An answer is required.");
        var key = requestKey.Trim();
        string responseJson;
        string hash;
        try
        {
            // Fingerprint the transport payload (not normalized grading text).
            // JSON whitespace and escape spelling are not part of the intent.
            responseJson = JsonSerializer.Serialize(answer);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new { exerciseId, revision, answer });
            hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            throw new UseCaseException(400, "learning.invalid_answer", "Answer is invalid JSON.");
        }

        SubmitAnswerOutcome outcome;
        try
        {
            var prior = session.FindAnswerReplay(key, hash);
            if (prior is not null)
                return AnswerResultDto.FromSession(session, prior);
            // Validate request without staging changes. A malformed submission
            // does not even consume an idle transition or a request key.
            session.ValidateAnswerForSubmission(exerciseId, revision, responseJson);
            var now = clock.GetUtcNow();
            await SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct);
            var lastActivity = session.LastActivityAt;
            outcome = session.SubmitAnswer(exerciseId, revision, key, hash, responseJson,
                Guid.NewGuid(), Guid.NewGuid(), now);
            if (outcome.Replayed)
                return AnswerResultDto.FromSession(session, outcome.Submission!);
            await studyActivity.CommitAsync(actor.Id, session, ObservedBetween(lastActivity, now), now, ct);
        }
        catch (DomainException ex) { throw MapSubmissionError(ex); }
        catch (UseCaseException ex) when (ex.Code is "learning.session_concurrent_update" or "learning.answer_concurrent_update")
        {
            // The failed EF save is atomic and the adapter clears tracked state.
            // Same key races replay the committed winner; different keys remain stale.
            var committed = await GetOwnedAsync(actor, sessionId, ct);
            AnswerSubmission? prior;
            try
            {
                prior = committed.FindAnswerReplay(key, hash);
            }
            catch (DomainException conflict) { throw MapSubmissionError(conflict); }
            if (prior is not null)
                return AnswerResultDto.FromSession(committed, prior);
            throw new UseCaseException(409, "learning.session_concurrent_update", "Refresh the session and retry.");
        }
        if (outcome.IdlePaused)
            throw new UseCaseException(409, "learning.session_paused", "Resume the session before answering.");
        return AnswerResultDto.FromSession(session, outcome.Submission!);
    }

    private static UseCaseException MapSubmissionError(DomainException ex) => new(
        ex.Code switch
        {
            "learning.conflicting_request" or "learning.session_paused" or "learning.session_not_open"
                or "learning.session_concurrent_update" or "learning.test_attempt_finalized" => 409,
            "learning.exercise_not_in_snapshot" => 404,
            "content.invalid_exercise" or "learning.unsupported_evaluator" => 409,
            _ => 400
        }, ex.Code, ex.Message);

    // A request-key conflict means a concurrent request with the same key
    // committed first. Re-read its recorded answer: same payload returns
    // that session, a different payload is a 409. Null means the commit
    // succeeded and the caller keeps its own result.
    private async Task<SessionDto?> CommitResolvingKeyConflict(Guid enrollmentId, string key, string payloadHash, CancellationToken ct)
    {
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        return null;
    }

    private async Task<SessionDto> ResolveKeyConflict(Guid enrollmentId, string key, string payloadHash, CancellationToken ct)
    {
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(409, "learning.conflicting_request", "The same request key was used with a different lesson, mode or restart choice.");
            var answered = await repository.FindByIdAsync(recorded.SessionId, ct);
            if (answered is not null)
                return await ObserveAsync(answered, ct);
        }
        throw new UseCaseException(409, "learning.request_key_conflict", "The same request key was used concurrently.");
    }

    // Strict names only: Enum.TryParse would also accept "0" and "1".
    private static bool TryParseMode(string? mode, out SessionMode parsed)
    {
        parsed = SessionMode.Study;
        if (string.IsNullOrWhiteSpace(mode))
            return false;
        var name = mode.Trim();
        if (name.Equals("Study", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Study;
            return true;
        }
        if (name.Equals("Practice", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Practice;
            return true;
        }
        if (name.Equals("Test", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Test;
            return true;
        }
        return false;
    }

    private static string ComputeHash(Guid lessonId, SessionMode mode, bool forceNew) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}|{forceNew}"))).ToLowerInvariant();

    private static ObservedStudyInterval? ObservedBetween(DateTimeOffset lastActivity, DateTimeOffset now) =>
        now > lastActivity ? ObservedStudyInterval.Between(lastActivity, now) : null;

    private static SessionDto ToDto(Session session) => SessionDto.FromSession(session);
}
