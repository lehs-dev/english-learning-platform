using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class SessionSubmissionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);
    private static readonly string Hash1 = new('a', 64);
    private static readonly string Hash2 = new('b', 64);

    [Theory]
    [InlineData(SessionMode.Study, false)]
    [InlineData(SessionMode.Study, true)]
    [InlineData(SessionMode.Practice, false)]
    [InlineData(SessionMode.Practice, true)]
    public void Latest_final_is_highest_server_attempt_not_best(SessionMode mode, bool firstCorrect)
    {
        var session = Create(mode);
        var exercise = session.Activities.Single(a => a.ExerciseId.HasValue).ExerciseId!.Value;
        var first = Submit(session, exercise, "one", Hash1, firstCorrect ? "a" : "b").Submission!;
        var second = Submit(session, exercise, "two", Hash2, firstCorrect ? "b" : "a").Submission!;
        Assert.Equal(1, first.AttemptNumber);
        Assert.Equal(2, second.AttemptNumber);
        Assert.Equal(firstCorrect, first.IsCorrect);
        Assert.Equal(!firstCorrect, second.IsCorrect);
        Assert.Same(second, session.LatestValidAttempt(exercise));
        Assert.Equal(2, session.AnswerSubmissions.Count);
        Assert.Equal(firstCorrect ? 5 : 0, first.EarnedPoints);
    }

    [Fact]
    public void Test_rejects_a_second_attempt_but_replays_the_original_request()
    {
        var session = Create(SessionMode.Test);
        var exercise = session.Activities.Single(a => a.ExerciseId.HasValue).ExerciseId!.Value;
        var originalRevision = session.Revision;
        var first = Submit(session, exercise, "one", Hash1, "b").Submission!;
        Assert.False(first.IsCorrect);

        var revision = session.Revision;
        var activityTime = session.LastActivityAt;
        var rejection = Assert.Throws<DomainException>(() => session.SubmitAnswer(
            exercise, revision, "two", Hash2, """{"selectedOptionIds":["a"]}""",
            Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(2)));
        Assert.Equal("learning.test_attempt_finalized", rejection.Code);

        var replay = session.SubmitAnswer(exercise, originalRevision, "one", Hash1,
            """{"selectedOptionIds":["b"]}""", Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(2));
        Assert.True(replay.Replayed);
        Assert.Same(first, replay.Submission);
        Assert.Same(first, Assert.Single(session.AnswerSubmissions));
        Assert.Equal(revision, session.Revision);
        Assert.Equal(activityTime, session.LastActivityAt);
    }

    [Fact]
    public void Replay_returns_old_attempt_after_new_attempt_and_does_not_touch_revision_or_time()
    {
        var session = Create();
        var exercise = session.Activities.Single(a => a.ExerciseId.HasValue).ExerciseId!.Value;
        var originalRevision = session.Revision;
        var first = Submit(session, exercise, "one", Hash1, "a").Submission!;
        Submit(session, exercise, "two", Hash2, "b");
        var currentRevision = session.Revision;
        var activityTime = session.LastActivityAt;
        var replay = session.SubmitAnswer(exercise, originalRevision, "one", Hash1,
            """{"selectedOptionIds":["a"]}""", Guid.NewGuid(), Guid.NewGuid(), Now.AddHours(1));
        Assert.True(replay.Replayed);
        Assert.Same(first, replay.Submission);
        Assert.Equal(currentRevision, session.Revision);
        Assert.Equal(activityTime, session.LastActivityAt);
        Assert.Equal(SessionStatus.Active, session.Status);
        Assert.Equal(2, session.AnswerSubmissions.Count);
        Assert.Equal("learning.conflicting_request", Assert.Throws<DomainException>(() =>
            Submit(session, exercise, "one", Hash2, "b")).Code);
    }

    [Theory]
    [InlineData("wrong_snapshot", "learning.exercise_not_in_snapshot")]
    [InlineData("stale", "learning.session_concurrent_update")]
    [InlineData("paused", "learning.session_paused")]
    [InlineData("terminal", "learning.session_not_open")]
    [InlineData("malformed", "learning.invalid_answer")]
    public void Rejections_leave_attempts_revision_and_clock_unchanged(string scenario, string code)
    {
        var session = Create();
        var exercise = session.Activities.Single(a => a.ExerciseId.HasValue).ExerciseId!.Value;
        if (scenario == "paused")
            session.Pause(Now, Guid.NewGuid());
        if (scenario == "terminal")
            session.Abandon(Now, Guid.NewGuid());
        var revision = session.Revision;
        var activityTime = session.LastActivityAt;
        var status = session.Status;
        var ex = Assert.Throws<DomainException>(() => session.SubmitAnswer(
            scenario == "wrong_snapshot" ? Guid.NewGuid() : exercise,
            scenario == "stale" ? Guid.NewGuid() : revision, "key", Hash1,
            scenario == "malformed" ? "null" : """{"selectedOptionIds":["a"]}""",
            Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(1)));
        Assert.Equal(code, ex.Code);
        Assert.Empty(session.AnswerSubmissions);
        Assert.Equal(revision, session.Revision);
        Assert.Equal(activityTime, session.LastActivityAt);
        Assert.Equal(status, session.Status);
    }

    [Theory]
    [InlineData(119999, false)]
    [InlineData(120000, true)]
    [InlineData(120001, true)]
    public void Uses_shared_idle_guard(int elapsedMilliseconds, bool paused)
    {
        var session = Create();
        var exercise = session.Activities.Single(a => a.ExerciseId.HasValue).ExerciseId!.Value;
        var outcome = session.SubmitAnswer(exercise, session.Revision, "key", Hash1,
            """{"selectedOptionIds":["a"]}""", Guid.NewGuid(), Guid.NewGuid(), Now.AddMilliseconds(elapsedMilliseconds));
        Assert.Equal(paused, outcome.IdlePaused);
        Assert.Equal(paused ? SessionStatus.Paused : SessionStatus.Active, session.Status);
        Assert.Equal(paused ? 0 : 1, session.AnswerSubmissions.Count);
        if (paused)
        {
            Assert.Null(outcome.Submission);
            Assert.Equal(Now.AddSeconds(120), session.PausedAt);
        }
    }

    [Fact]
    public void Legacy_session_never_grades_current_course_exercise()
    {
        var session = Session.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), SessionMode.Study,
            "Old lesson", "Saved instruction", "start", "hash", 80, Guid.NewGuid(), Now);
        Assert.Equal("learning.exercise_not_in_snapshot", Assert.Throws<DomainException>(() =>
            Submit(session, Guid.NewGuid(), "key", Hash1, "a")).Code);
        Assert.Empty(session.AnswerSubmissions);
    }

    private static SubmitAnswerOutcome Submit(Session session, Guid exercise, string key, string hash, string option) =>
        session.SubmitAnswer(exercise, session.Revision, key, hash, System.Text.Json.JsonSerializer.Serialize(new { selectedOptionIds = new[] { option } }),
            Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(1));

    private static Session Create(SessionMode mode = SessionMode.Study)
    {
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Travel", ProficiencyLevel.A1, Guid.NewGuid());
        var lesson = Guid.NewGuid();
        course.AddLesson(lesson, "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.Mcq,
            """{"prompt":"Choose","options":[{"id":"a","text":"Hello"},{"id":"b","text":"Bye"}]}""",
            """{"correctOptionIds":["a"]}""", "Explain", 5, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Approve(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Publish(Guid.NewGuid(), Now, Guid.NewGuid());
        return Session.CreateFromLesson(Guid.NewGuid(), Guid.NewGuid(), course, course.Lessons.Single(), mode,
            "start", "hash", 80, ThresholdSource.Global, Guid.NewGuid(), Now);
    }
}
