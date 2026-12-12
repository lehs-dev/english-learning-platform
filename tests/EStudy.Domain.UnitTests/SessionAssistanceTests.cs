using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class SessionAssistanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);
    private static readonly string AnswerHash = new('a', 64);
    private const string Prompt = """{"prompt":"Choose","options":[{"id":"a","text":"Hello"},{"id":"b","text":"Bye"}]}""";
    private const string Rubric = """{"correctOptionIds":["a"]}""";
    private const string CorrectAnswer = """{"selectedOptionIds":["a"]}""";

    [Theory]
    [InlineData(SessionMode.Study)]
    [InlineData(SessionMode.Practice)]
    public void Authored_hint_is_pinned_and_does_not_reduce_score_or_perfect_eligibility(SessionMode mode)
    {
        var session = Create(mode, hint: "  Think of a greeting.  ");
        var activity = Assert.Single(session.Activities, a => a.ExerciseId.HasValue);
        var exercise = activity.ExerciseId!.Value;
        Assert.Equal("Think of a greeting.", activity.Hint);
        Assert.False(session.IsPerfect);

        var revision = session.Revision;
        var receipt = Use(session, exercise, AssistanceKind.Hint, "hint");
        Assert.Equal(session.Id, receipt.SessionId);
        Assert.Equal(activity.BlockId, receipt.BlockId);
        Assert.Equal(revision, receipt.ExpectedRevision);
        Assert.Equal(session.Revision, receipt.ResultRevision);
        Assert.Equal(Now.AddSeconds(1), receipt.OccurredAt);
        Assert.Equal(receipt.OccurredAt, session.LastActivityAt);
        Assert.Empty(session.AnswerSubmissions);

        var attempt = Answer(session, exercise, "answer");
        Assert.True(attempt.HintUsed);
        Assert.False(attempt.Revealed);
        Assert.Equal(5, attempt.EarnedPoints);
        Complete(session);
        Assert.Equal(5m, session.Completion!.EarnedPoints);
        Assert.True(session.IsPerfect);
    }

    [Fact]
    public void Reveal_after_a_credited_answer_is_rejected_and_completion_keeps_the_points()
    {
        var session = Create();
        var exercise = RequiredExercise(session);
        var beforeReveal = Answer(session, exercise, "first-answer");
        var error = Assert.Throws<DomainException>(() => Use(session, exercise, AssistanceKind.Reveal, "reveal"));
        Assert.Equal("learning.answer_already_credited", error.Code);

        Assert.Same(beforeReveal, session.FindAnswerReplay("first-answer", AnswerHash));
        Assert.Equal(5, beforeReveal.EarnedPoints);
        Assert.False(beforeReveal.Revealed);
        Assert.Equal(5, session.EffectiveEarnedPoints(beforeReveal));
        Assert.Empty(session.Assistance);

        Complete(session);
        Assert.Equal(5m, session.Completion!.EarnedPoints);
        Assert.Equal(5m, session.Completion.MaxPoints);
        Assert.True(session.IsPerfect);
    }

    [Fact]
    public void Reveal_does_not_substitute_for_an_answer_and_correct_retries_remain_zero()
    {
        var session = Create(SessionMode.Practice);
        var exercise = RequiredExercise(session);
        Use(session, exercise, AssistanceKind.Reveal, "reveal");
        Assert.Empty(session.AnswerSubmissions);
        Assert.Equal("learning.required_activity_incomplete", Assert.Throws<DomainException>(() => Complete(session)).Code);

        var answer = Answer(session, exercise, "answer");
        var retry = Answer(session, exercise, "retry");
        Assert.True(answer.IsCorrect);
        Assert.True(retry.IsCorrect);
        Assert.True(answer.Revealed);
        Assert.True(retry.Revealed);
        Assert.Equal(0, answer.EarnedPoints);
        Assert.Equal(0, retry.EarnedPoints);
        Assert.Equal(2, retry.AttemptNumber);

        Complete(session);
        Assert.Equal(0m, session.Completion!.EarnedPoints);
        Assert.False(session.IsPerfect);
    }

    [Fact]
    public void Revealing_an_optional_exercise_blocks_perfect_even_when_all_required_points_are_earned()
    {
        var session = Create(withOptionalExercise: true);
        var optional = session.Activities.Single(a => a.ExerciseId.HasValue && !a.Required).ExerciseId!.Value;
        Use(session, optional, AssistanceKind.Reveal, "optional-reveal");
        Answer(session, RequiredExercise(session), "required-answer");

        Complete(session);
        Assert.Equal(100m, session.Completion!.ScorePercent);
        Assert.True(session.Completion.Passed);
        Assert.False(session.IsPerfect);
    }

    [Fact]
    public void Exact_assistance_replay_returns_original_receipt_without_changing_state_even_when_paused()
    {
        var session = Create();
        var exercise = RequiredExercise(session);
        var receipt = Use(session, exercise, AssistanceKind.Hint, "hint");
        session.Pause(Now.AddSeconds(2), Guid.NewGuid());
        var revision = session.Revision;
        var replay = session.UseAssistance(exercise, AssistanceKind.Hint, receipt.ExpectedRevision, "hint", Guid.NewGuid(), Now.AddMinutes(3));

        Assert.Same(receipt, replay);
        Assert.Equal(SessionStatus.Paused, session.Status);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(receipt.OccurredAt, session.LastActivityAt);
        Assert.Single(session.Assistance);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            session.FindAssistanceReplay(exercise, AssistanceKind.Reveal, receipt.ExpectedRevision, "hint")).Code);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            session.FindAssistanceReplay(exercise, AssistanceKind.Hint, revision, "hint")).Code);
    }

    [Fact]
    public void A_different_key_cannot_repeat_assistance_or_reuse_a_key_from_another_learning_action()
    {
        var session = Create();
        var exercise = RequiredExercise(session);
        Answer(session, exercise, "answer");
        var receipt = Use(session, exercise, AssistanceKind.Hint, "hint");

        Assert.Equal("learning.assistance_already_used", Assert.Throws<DomainException>(() =>
            Use(session, exercise, AssistanceKind.Hint, "another-hint")).Code);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            Use(session, exercise, AssistanceKind.Reveal, "answer")).Code);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            Answer(session, exercise, "hint")).Code);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            session.Complete(session.Revision, "hint", Guid.NewGuid(), Now.AddSeconds(3))).Code);
        Assert.Equal(receipt.ResultRevision, session.Revision);
        Assert.Same(receipt, Assert.Single(session.Assistance));
    }

    [Theory]
    [InlineData(AssistanceKind.Hint)]
    [InlineData(AssistanceKind.Reveal)]
    public void Test_disallows_both_kinds_without_advancing_revision_or_time(AssistanceKind kind)
    {
        var session = Create(SessionMode.Test);
        var revision = session.Revision;

        Assert.Equal("learning.assistance_not_allowed", Assert.Throws<DomainException>(() =>
            Use(session, RequiredExercise(session), kind, "test-assistance")).Code);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(Now, session.LastActivityAt);
        Assert.Empty(session.Assistance);
    }

    [Theory]
    [InlineData("missing_hint", "learning.hint_unavailable")]
    [InlineData("foreign_exercise", "learning.exercise_not_in_snapshot")]
    [InlineData("stale", "learning.session_concurrent_update")]
    [InlineData("paused", "learning.session_paused")]
    [InlineData("idle", "learning.session_paused")]
    [InlineData("terminal", "learning.session_not_open")]
    [InlineData("legacy", "learning.snapshot_required")]
    public void Invalid_assistance_preserves_attempts_revision_and_clock(string scenario, string code)
    {
        var session = scenario == "legacy"
            ? Session.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), SessionMode.Study,
                "Old lesson", "Saved instruction", "start", "hash", 80, Guid.NewGuid(), Now)
            : Create(hint: null);
        if (scenario == "paused")
            session.Pause(Now, Guid.NewGuid());
        if (scenario == "terminal")
            session.Abandon(Now, Guid.NewGuid());
        var revision = session.Revision;
        var exercise = scenario is "foreign_exercise" or "legacy" ? Guid.NewGuid() : RequiredExercise(session);

        var error = Assert.Throws<DomainException>(() => session.UseAssistance(exercise,
            scenario == "missing_hint" ? AssistanceKind.Hint : AssistanceKind.Reveal,
            scenario == "stale" ? Guid.NewGuid() : revision, "key", Guid.NewGuid(),
            Now.AddSeconds(scenario == "idle" ? 120 : 1)));

        Assert.Equal(code, error.Code);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(Now, session.LastActivityAt);
        Assert.Empty(session.AnswerSubmissions);
        Assert.Empty(session.Assistance);
    }

    [Fact]
    public void Invalid_authored_hint_leaves_course_revision_and_lesson_blocks_unchanged()
    {
        var course = CreateCourse();
        var lesson = Assert.Single(course.Lessons);
        var revision = course.Revision;

        Assert.Equal("content.invalid_text", Assert.Throws<DomainException>(() =>
            course.AddExercise(lesson.Id, ExerciseType.Mcq, Prompt, Rubric, null, 5, true,
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('a', 2001))).Code);
        Assert.Equal(revision, course.Revision);
        Assert.Single(lesson.Blocks);
    }

    private static Guid RequiredExercise(Session session) =>
        session.Activities.Single(a => a.ExerciseId.HasValue && a.Required).ExerciseId!.Value;

    private static SessionAssistance Use(Session session, Guid exercise, AssistanceKind kind, string key) =>
        session.UseAssistance(exercise, kind, session.Revision, key, Guid.NewGuid(), Now.AddSeconds(1));

    private static AnswerSubmission Answer(Session session, Guid exercise, string key) =>
        session.SubmitAnswer(exercise, session.Revision, key, AnswerHash, CorrectAnswer,
            Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(2)).Submission!;

    private static void Complete(Session session) =>
        session.Complete(session.Revision, "complete", Guid.NewGuid(), Now.AddSeconds(3));

    private static CourseVersion CreateCourse()
    {
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Travel", ProficiencyLevel.A1, Guid.NewGuid());
        course.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        return course;
    }

    private static Session Create(SessionMode mode = SessionMode.Study, string? hint = "Think of a greeting.", bool withOptionalExercise = false)
    {
        var course = CreateCourse();
        var lesson = Assert.Single(course.Lessons);
        course.AddExercise(lesson.Id, ExerciseType.Mcq, Prompt, Rubric, null, 5, true,
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), hint);
        if (withOptionalExercise)
            course.AddExercise(lesson.Id, ExerciseType.Mcq, Prompt, Rubric, null, 5, false,
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Approve(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Publish(Guid.NewGuid(), Now, Guid.NewGuid());
        return Session.CreateFromLesson(Guid.NewGuid(), Guid.NewGuid(), course, lesson, mode,
            "start", "hash", 80, ThresholdSource.Global, Guid.NewGuid(), Now);
    }
}
