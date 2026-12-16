using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

public sealed class Session
{
    private readonly List<SessionActivity> _activities = [];
    private readonly List<AnswerSubmission> _answerSubmissions = [];
    private readonly List<SessionAssistance> _assistance = [];
    public IReadOnlyList<AnswerSubmission> AnswerSubmissions =>
        _answerSubmissions.AsReadOnly();
    public IReadOnlyList<SessionAssistance> Assistance =>
        _assistance.AsReadOnly();

    private Session() { }

    // Null for pre-UC-20 sessions; their saved text remains authoritative.
    public const int CourseLessonSnapshotVersion = 2;
    public int? SnapshotVersion { get; private set; }
    public bool IsCourseLesson =>
        SnapshotVersion == CourseLessonSnapshotVersion;
    private bool HasActivitySnapshot =>
        SnapshotVersion is 1 or CourseLessonSnapshotVersion;
    public int? IdleTimeoutSeconds { get; private set; }
    public string? AttemptSelection { get; private set; }
    public IReadOnlyList<SessionActivity> Activities =>
        _activities.OrderBy(a => a.Position).ToList().AsReadOnly();
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid LessonId { get; private set; }
    public SessionMode Mode { get; private set; }
    public SessionStatus Status { get; private set; }
    public int Cursor { get; private set; }
    public decimal EffectivePassThreshold { get; private set; }
    public ThresholdSource ThresholdSource { get; private set; }
    public Guid? ScorePolicyId { get; private set; }
    public string LessonTitle { get; private set; } = null!;
    public string LessonInstruction { get; private set; } = null!;
    public string StartRequestKey { get; private set; } = null!;
    public string StartPayloadHash { get; private set; } = null!;
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public DateTimeOffset? PausedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid Revision { get; private set; }
    public SessionCompletion? Completion { get; private set; }

    public bool IsOpen =>
        Status is SessionStatus.Active or SessionStatus.Paused;
    public bool IsPerfect =>
        Status == SessionStatus.Completed
        && Completion is { MaxPoints: > 0 } completion
        && completion.EarnedPoints == completion.MaxPoints
        && !_assistance.Any(a => a.Kind == AssistanceKind.Reveal);

    public static Session Create(
        Guid id,
        Guid enrollmentId,
        Guid courseVersionId,
        Guid lessonId,
        SessionMode mode,
        string lessonTitle,
        string lessonInstruction,
        string requestKey,
        string payloadHash,
        decimal threshold,
        Guid revision,
        DateTimeOffset now,
        ThresholdSource thresholdSource = ThresholdSource.Global,
        Guid? scorePolicyId = null
    )
    {
        if (
            id == Guid.Empty
            || enrollmentId == Guid.Empty
            || courseVersionId == Guid.Empty
            || lessonId == Guid.Empty
            || revision == Guid.Empty
        )
            throw new DomainException(
                "learning.invalid_id",
                "Identifiers are required."
            );
        if (!Enum.IsDefined(mode))
            throw new DomainException(
                "learning.invalid_mode",
                "Invalid session mode."
            );
        var key = SessionStartRequest.ValidateKey(requestKey, payloadHash);
        if (
            !ScoringPolicyVersion.IsThresholdValid(threshold)
            || !Enum.IsDefined(thresholdSource)
            || scorePolicyId == Guid.Empty
        )
            throw new DomainException(
                "learning.invalid_threshold",
                "Pass threshold must be 0-100."
            );
        return new Session
        {
            Id = id,
            EnrollmentId = enrollmentId,
            CourseVersionId = courseVersionId,
            LessonId = lessonId,
            Mode = mode,
            Status = SessionStatus.Active,
            Cursor = 0,
            EffectivePassThreshold = threshold,
            ThresholdSource = thresholdSource,
            ScorePolicyId = scorePolicyId,
            LessonTitle = RequireText(lessonTitle, 160),
            LessonInstruction = RequireText(lessonInstruction, 4000),
            StartRequestKey = key,
            StartPayloadHash = payloadHash,
            StartedAt = now,
            LastActivityAt = now,
            UpdatedAt = now,
            Revision = revision,
        };
    }

    // UC-06: snapshot the enrolled version, not a current publication or
    // mutable authoring DTO. Only approved settings are pinned (P-01/02/03/06).
    public static Session CreateFromLesson(
        Guid id,
        Guid enrollmentId,
        CourseVersion version,
        Lesson lesson,
        SessionMode mode,
        string requestKey,
        string payloadHash,
        decimal threshold,
        ThresholdSource thresholdSource,
        Guid revision,
        DateTimeOffset now,
        Guid? scorePolicyId = null,
        bool courseLesson = false
    )
    {
        var activities = SessionActivity.CaptureLesson(id, version, lesson);
        var session = Create(
            id,
            enrollmentId,
            version.Id,
            lesson.Id,
            courseLesson ? SessionMode.Study : mode,
            lesson.Title,
            lesson.InstructionText,
            requestKey,
            payloadHash,
            threshold,
            revision,
            now,
            thresholdSource,
            scorePolicyId
        );
        session._activities.AddRange(activities);
        session.SnapshotVersion = courseLesson
            ? CourseLessonSnapshotVersion
            : 1;
        session.IdleTimeoutSeconds = courseLesson ? null : 120;
        session.AttemptSelection = "LatestValidFinal";
        return session;
    }

    private TimeSpan IdleLimit =>
        TimeSpan.FromSeconds(IdleTimeoutSeconds ?? 120);

    // P-06 / BR-027: the deadline is inclusive and independent of request
    // arrival frequency. Reads and background heartbeats never refresh it.
    public bool AutoPauseIfIdle(DateTimeOffset now, Guid revision)
    {
        if (
            IsCourseLesson
            || Status != SessionStatus.Active
            || now - LastActivityAt < IdleLimit
        )
            return false;
        PauseAt(LastActivityAt + IdleLimit, now, revision);
        return true;
    }

    public bool Pause(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        if (Status == SessionStatus.Paused)
            return false;
        if (AutoPauseIfIdle(now, revision))
            return true;
        PauseAt(now < LastActivityAt ? LastActivityAt : now, now, revision);
        return true;
    }

    public bool Resume(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        // An explicit resume may discover an expired Active session.
        AutoPauseIfIdle(now, revision);
        if (Status == SessionStatus.Active)
            return false;
        var resumedAt = now < PausedAt!.Value ? PausedAt.Value : now;
        SetRevision(revision, resumedAt);
        Status = SessionStatus.Active;
        LastActivityAt = resumedAt;
        PausedAt = null;
        return true;
    }

    // Call only after a learning action is accepted, using the same
    // server timestamp as the idle guard. A read/poll/replayed key must
    // never call this method.
    public void RecordAcceptedActivity(DateTimeOffset now, Guid revision)
    {
        if (
            Status != SessionStatus.Active
            || (!IsCourseLesson && now - LastActivityAt >= IdleLimit)
        )
            throw new DomainException(
                "learning.session_paused",
                "Resume the session before recording learning activity."
            );
        SetRevision(revision, now);
        if (now > LastActivityAt)
            LastActivityAt = now;
    }

    private void PauseAt(
        DateTimeOffset pausedAt,
        DateTimeOffset observedAt,
        Guid revision
    )
    {
        SetRevision(revision, observedAt < pausedAt ? pausedAt : observedAt);
        Status = SessionStatus.Paused;
        PausedAt = pausedAt;
    }

    private void RequireOpen()
    {
        if (!IsOpen)
            throw new DomainException(
                "learning.session_not_open",
                "Only an open session can change state."
            );
    }

    private void SetRevision(Guid revision, DateTimeOffset now)
    {
        if (revision == Guid.Empty)
            throw new DomainException(
                "learning.invalid_id",
                "Revision is required."
            );
        Revision = revision;
        UpdatedAt = now < UpdatedAt ? UpdatedAt : now;
    }

    // BR-025: starting over ends the open session; its history is kept.
    public void Abandon(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        if (revision == Revision)
            throw new DomainException(
                "learning.invalid_id",
                "A new revision is required."
            );
        SetRevision(revision, now);
        Status = SessionStatus.Abandoned;
        EndedAt = UpdatedAt;
        PausedAt = null;
    }

    // UC-07: replay before revision/state checks, after Application ownership.
    // Only the session root can add a final attempt; no attempt on invalid input.
    public AnswerSubmission? FindAnswerReplay(
        string requestKey,
        string payloadHash
    )
    {
        RejectAssistanceKeyReuse(requestKey);
        var prior = _answerSubmissions.SingleOrDefault(a =>
            string.Equals(a.RequestKey, requestKey, StringComparison.Ordinal)
        );
        if (
            prior is not null
            && !string.Equals(
                prior.PayloadHash,
                payloadHash,
                StringComparison.Ordinal
            )
        )
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used with a different answer."
            );
        return prior;
    }

    public AnswerSubmission? LatestValidAttempt(Guid exerciseId) =>
        _answerSubmissions
            .Where(a => a.ExerciseId == exerciseId)
            .MaxBy(a => a.AttemptNumber);

    public bool HasUsedAssistance(Guid exerciseId, AssistanceKind kind) =>
        _assistance.Any(a => a.ExerciseId == exerciseId && a.Kind == kind);

    public bool HasCreditedAnswer(Guid exerciseId) =>
        _answerSubmissions.Any(attempt =>
            attempt.ExerciseId == exerciseId && attempt.EarnedPoints > 0
        );

    public int EffectiveEarnedPoints(AnswerSubmission attempt) =>
        HasUsedAssistance(attempt.ExerciseId, AssistanceKind.Reveal)
            ? 0
            : attempt.EarnedPoints;

    public SessionAssistance? FindAssistanceReplay(
        Guid exerciseId,
        AssistanceKind kind,
        Guid expectedRevision,
        string requestKey
    )
    {
        if (
            _answerSubmissions.Any(a => a.RequestKey == requestKey)
            || _activities.Any(a => a.AcknowledgmentKey == requestKey)
            || Completion?.RequestKey == requestKey
        )
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used for another learning action."
            );

        var prior = _assistance.SingleOrDefault(a =>
            a.RequestKey == requestKey
        );
        if (
            prior is not null
            && (
                prior.ExerciseId != exerciseId
                || prior.Kind != kind
                || prior.ExpectedRevision != expectedRevision
            )
        )
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used for another assistance action."
            );
        return prior;
    }

    public void ValidateAssistance(
        Guid exerciseId,
        AssistanceKind kind,
        Guid expectedRevision
    ) => _ = ExerciseForAssistance(exerciseId, kind, expectedRevision);

    public SessionAssistance UseAssistance(
        Guid exerciseId,
        AssistanceKind kind,
        Guid expectedRevision,
        string requestKey,
        Guid revision,
        DateTimeOffset now
    )
    {
        var prior = FindAssistanceReplay(
            exerciseId,
            kind,
            expectedRevision,
            requestKey
        );
        if (prior is not null)
            return prior;
        RequireNewCommand(requestKey, revision);
        var activity = ExerciseForAssistance(
            exerciseId,
            kind,
            expectedRevision
        );
        RecordAcceptedActivity(now, revision);
        var accepted = new SessionAssistance(
            Id,
            exerciseId,
            activity.BlockId,
            kind,
            requestKey,
            expectedRevision,
            revision,
            LastActivityAt
        );
        _assistance.Add(accepted);
        return accepted;
    }

    private SessionActivity ExerciseForAssistance(
        Guid exerciseId,
        AssistanceKind kind,
        Guid expectedRevision
    )
    {
        RequireActiveSnapshot(expectedRevision);
        if (!Enum.IsDefined(kind))
            throw new DomainException(
                "learning.invalid_assistance_kind",
                "Invalid assistance kind."
            );
        if (Mode == SessionMode.Test)
            throw new DomainException(
                "learning.assistance_not_allowed",
                "Hints and reveals are unavailable in Test mode."
            );
        var activity = RequireExercise(exerciseId);
        if (activity.SchemaVersion == QuizExercise.Version)
            throw new DomainException(
                "learning.assistance_not_allowed",
                "Nộp Quiz để xem đáp án và lời giải."
            );
        if (HasUsedAssistance(exerciseId, kind))
            throw new DomainException(
                "learning.assistance_already_used",
                "This assistance has already been used for this exercise."
            );
        if (kind == AssistanceKind.Hint && activity.Hint is null)
            throw new DomainException(
                "learning.hint_unavailable",
                "This exercise has no hint."
            );
        if (kind == AssistanceKind.Reveal)
        {
            if (HasCreditedAnswer(exerciseId))
                throw new DomainException(
                    "learning.answer_already_credited",
                    "Câu này đã có điểm. Đáp án sẽ xuất hiện trong kết quả hoàn thành."
                );
            activity.ValidateReveal();
        }
        return activity;
    }

    private void RejectAssistanceKeyReuse(string requestKey)
    {
        if (_assistance.Any(a => a.RequestKey == requestKey))
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used for an assistance action."
            );
    }

    public bool HasAcknowledgmentReplay(
        Guid blockId,
        Guid expectedRevision,
        string requestKey
    )
    {
        RejectAssistanceKeyReuse(requestKey);
        var prior = _activities.SingleOrDefault(a =>
            string.Equals(
                a.AcknowledgmentKey,
                requestKey,
                StringComparison.Ordinal
            )
        );
        if (prior is null)
            return false;
        if (
            prior.BlockId != blockId
            || prior.AcknowledgmentExpectedRevision != expectedRevision
        )
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used for another acknowledgment."
            );
        return true;
    }

    public void ValidateAcknowledgment(Guid blockId, Guid expectedRevision) =>
        _ = InstructionForAcknowledgment(blockId, expectedRevision);

    public void AcknowledgeInstruction(
        Guid blockId,
        Guid expectedRevision,
        string requestKey,
        Guid revision,
        DateTimeOffset now
    )
    {
        RequireNewCommand(requestKey, revision);
        if (HasAcknowledgmentReplay(blockId, expectedRevision, requestKey))
            return;
        var block = InstructionForAcknowledgment(blockId, expectedRevision);
        RecordAcceptedActivity(now, revision);
        block.Acknowledge(LastActivityAt, requestKey, expectedRevision);
    }

    private SessionActivity InstructionForAcknowledgment(
        Guid blockId,
        Guid expectedRevision
    )
    {
        RequireActiveSnapshot(expectedRevision);
        var block = _activities.SingleOrDefault(a =>
            a.BlockId == blockId && a.RequiresAcknowledgment
        )
            ?? throw new DomainException(
                "learning.instruction_not_in_snapshot",
                "Required instruction not found."
            );
        if (block.AcknowledgedAt is not null)
            throw new DomainException(
                "learning.instruction_already_acknowledged",
                "Instruction already acknowledged."
            );
        return block;
    }

    public bool HasCompletionReplay(Guid expectedRevision, string requestKey)
    {
        RejectAssistanceKeyReuse(requestKey);
        if (
            Completion is null
            || !string.Equals(
                Completion.RequestKey,
                requestKey,
                StringComparison.Ordinal
            )
        )
            return false;
        if (Completion.ExpectedRevision != expectedRevision)
            throw new DomainException(
                "learning.conflicting_request",
                "The request key was used for another completion."
            );
        return true;
    }

    public void ValidateCompletion(Guid expectedRevision) =>
        _ = ScoreForCompletion(expectedRevision);

    public void Complete(
        Guid expectedRevision,
        string requestKey,
        Guid revision,
        DateTimeOffset now
    )
    {
        RequireNewCommand(requestKey, revision);
        RejectAssistanceKeyReuse(requestKey);
        var score = ScoreForCompletion(expectedRevision);
        RecordAcceptedActivity(now, revision);
        Status = SessionStatus.Completed;
        EndedAt = CompletedAt = UpdatedAt;
        Completion = new SessionCompletion(
            Id,
            requestKey,
            expectedRevision,
            score
        );
    }

    private CompletionScore ScoreForCompletion(Guid expectedRevision)
    {
        RequireActiveSnapshot(expectedRevision);
        var attempts = _answerSubmissions.Select(
            attempt => new CompletionAttempt(
                attempt.ExerciseId,
                attempt.AttemptNumber,
                true,
                EffectiveEarnedPoints(attempt)
            )
        );
        return CompletionScoring.ForSession(
            _activities,
            attempts,
            EffectivePassThreshold,
            IsCourseLesson
        );
    }

    private void RequireActiveSnapshot(Guid expectedRevision)
    {
        RequireActiveRevision(expectedRevision);
        if (!HasActivitySnapshot)
            throw new DomainException(
                "learning.snapshot_required",
                "Start a new session to use these activities."
            );
    }

    private void RequireNewCommand(string requestKey, Guid revision)
    {
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException(
                "learning.invalid_id",
                "A new revision is required."
            );
        RequireRequestKey(requestKey);
    }

    private static void RequireRequestKey(string requestKey)
    {
        if (
            string.IsNullOrWhiteSpace(requestKey)
            || requestKey.Length > 64
            || requestKey != requestKey.Trim()
        )
            throw new DomainException(
                "learning.invalid_request_key",
                "A valid request key is required."
            );
    }

    public SubmitAnswerOutcome SubmitAnswer(
        Guid exerciseId,
        Guid expectedRevision,
        string requestKey,
        string payloadHash,
        string responseJson,
        Guid submissionId,
        Guid nextRevision,
        DateTimeOffset now
    ) =>
        SubmitAnswer(
            new SessionAnswer(exerciseId, expectedRevision, responseJson),
            requestKey,
            payloadHash,
            submissionId,
            nextRevision,
            now
        );

    public SubmitAnswerOutcome SubmitAnswer(
        SessionAnswer answer,
        string requestKey,
        string payloadHash,
        Guid submissionId,
        Guid nextRevision,
        DateTimeOffset now
    )
    {
        var exerciseId = answer.ExerciseId;
        var expectedRevision = answer.ExpectedRevision;
        if (
            exerciseId == Guid.Empty
            || expectedRevision == Guid.Empty
            || submissionId == Guid.Empty
            || nextRevision == Guid.Empty
            || nextRevision == Revision
        )
            throw new DomainException(
                "learning.invalid_id",
                "Exercise, submission and revision identifiers are required."
            );
        RequireRequestKey(requestKey);
        if (string.IsNullOrWhiteSpace(payloadHash) || payloadHash.Length != 64)
            throw new DomainException(
                "learning.invalid_request",
                "A valid payload hash is required."
            );

        var replay = FindAnswerReplay(requestKey, payloadHash);
        if (replay is not null)
            return new(replay, true, false);
        var activity = RequireAnswerableExercise(exerciseId, expectedRevision);
        var grade = answer.Evaluate(activity);
        if (AutoPauseIfIdle(now, nextRevision))
            return new(null, false, true);
        var number = checked(
            (LatestValidAttempt(exerciseId)?.AttemptNumber ?? 0) + 1
        );
        var acceptedAt = now < LastActivityAt ? LastActivityAt : now;
        var attempt = AnswerSubmission.Create(
            submissionId,
            activity,
            requestKey,
            payloadHash,
            number,
            answer.ResponseJson,
            grade,
            nextRevision,
            acceptedAt,
            HasUsedAssistance(exerciseId, AssistanceKind.Hint),
            HasUsedAssistance(exerciseId, AssistanceKind.Reveal)
        );
        RecordAcceptedActivity(acceptedAt, nextRevision);
        _answerSubmissions.Add(attempt);
        return new(attempt, false, false);
    }

    // Only the frozen exercise is graded in preflight. State is checked again on submission.
    public SessionAnswer ValidateAnswerForSubmission(
        Guid exerciseId,
        Guid expectedRevision,
        string responseJson
    ) =>
        new(
            RequireAnswerableExercise(exerciseId, expectedRevision),
            expectedRevision,
            responseJson
        );

    private SessionActivity RequireExercise(Guid exerciseId)
    {
        var activity = HasActivitySnapshot
            ? _activities.SingleOrDefault(activity =>
                activity.Type == BlockType.Exercise
                && activity.ExerciseId == exerciseId
            )
            : null;
        return activity
            ?? throw new DomainException(
                "learning.exercise_not_in_snapshot",
                "Exercise not found in this session snapshot."
            );
    }

    private SessionActivity RequireAnswerableExercise(
        Guid exerciseId,
        Guid expectedRevision
    )
    {
        RequireActiveRevision(expectedRevision);
        var activity = RequireExercise(exerciseId);
        if (
            Mode == SessionMode.Test
            && LatestValidAttempt(exerciseId) is not null
        )
            throw new DomainException(
                "learning.test_attempt_finalized",
                "This exercise already has a final answer in this test."
            );
        return activity;
    }

    private void RequireActiveRevision(Guid expectedRevision)
    {
        if (Status != SessionStatus.Active)
            throw new DomainException(
                Status == SessionStatus.Paused
                    ? "learning.session_paused"
                    : "learning.session_not_open",
                "Only an active session can change."
            );
        if (Revision != expectedRevision)
            throw new DomainException(
                "learning.session_concurrent_update",
                "Refresh the session and retry."
            );
    }

    private static string RequireText(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException(
                "learning.invalid_text",
                "Text is required and must fit the length limit."
            );
        return value.Trim();
    }
}
