using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class SessionUseCaseTests
{
    private static readonly Guid LearnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid VersionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Lesson1 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Lesson2 = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid EnrollmentId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 5, 0, 0, TimeSpan.Zero);
    private static Actor Learner() => new(LearnerId, new HashSet<string>());

    [Theory]
    [InlineData("Quiz")]
    [InlineData("0")]
    [InlineData("")]
    public async Task StartInvalidModeReturns400(string mode)
    {
        var store = ReadyStore();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, mode, Guid.NewGuid().ToString(), false, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("learning.invalid_mode", ex.Code);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task StartEmptyRequestKeyReturns400()
    {
        var store = ReadyStore();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", " ", false, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("learning.invalid_request_key", ex.Code);
    }

    [Fact]
    public async Task StartMissingEnrollmentReturns404()
    {
        var store = new Store { Course = PublishedCourse() };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), Guid.NewGuid(), Lesson1, "Study", Guid.NewGuid().ToString(), false, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task StartOtherLearnerEnrollmentReturns404()
    {
        var store = ReadyStore();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(new Actor(OtherId, new HashSet<string>()), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task StartMissingLessonReturns404()
    {
        var store = ReadyStore();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Guid.NewGuid(), "Study", Guid.NewGuid().ToString(), false, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task StartCreatesActiveSessionWithSnapshot()
    {
        var store = ReadyStore();
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "practice", Guid.NewGuid().ToString(), false, default);
        Assert.Equal(EnrollmentId, dto.EnrollmentId);
        Assert.Equal(VersionId, dto.CourseVersionId);
        Assert.Equal(Lesson1, dto.LessonId);
        Assert.Equal("Practice", dto.Mode);
        Assert.Equal("Active", dto.Status);
        Assert.Equal(0, dto.Cursor);
        Assert.Equal(80m, dto.EffectivePassThreshold);
        Assert.Equal("Global", dto.ThresholdSource);
        Assert.Equal("Greetings", dto.LessonTitle);
        Assert.Equal("Say hello", dto.LessonInstruction);
        Assert.Single(store.Sessions);
        Assert.Equal(1, store.Commits);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TeacherLessonCompletesWithoutThresholdAndKeepsQuizRetakes(bool submitQuiz)
    {
        var store = ReadyStore();
        store.AcademicTeacher = true;
        var clock = new TestClock(Now);
        var service = Service(store, clock);
        var open = await service.StartAsync(Learner(), EnrollmentId, Lesson2, "Test", "teacher-start", false, default);
        Assert.Equal("Study", open.Mode);
        Assert.Equal(Session.CourseLessonSnapshotVersion, open.SnapshotVersion);
        Assert.Null(open.ModeSettings);

        clock.Now = Now.AddMinutes(20);
        var current = await service.StartAsync(Learner(), EnrollmentId, Lesson2, "Study", "teacher-resume", false, default);
        Assert.Equal(open.Id, current.Id);
        Assert.Equal("Active", current.Status);
        var revision = current.Revision;
        if (submitQuiz)
        {
            var exerciseId = current.Activities!.Single(activity => activity.SchemaVersion == QuizExercise.Version).ExerciseId!.Value;
            var wrongChoice = JsonSerializer.SerializeToElement(new { selectedOptionIds = new[] { "b" } });
            var first = await service.SubmitAnswerAsync(Learner(), open.Id, exerciseId, revision, "wrong", wrongChoice, default);
            Assert.Equal(0, first.EarnedPoints);
            Assert.Equal("Bye", Assert.Single(first.QuizReview!).Reference);
            var replay = await service.SubmitAnswerAsync(Learner(), open.Id, exerciseId, revision, "wrong", wrongChoice, default);
            Assert.Equal(first.SubmissionId, replay.SubmissionId);
            var correctChoice = JsonSerializer.SerializeToElement(new { selectedOptionIds = new[] { "a" } });
            var second = await service.SubmitAnswerAsync(Learner(), open.Id, exerciseId, first.Revision, "correct", correctChoice, default);
            Assert.Equal(1, second.EarnedPoints);
            var third = await service.SubmitAnswerAsync(Learner(), open.Id, exerciseId, second.Revision, "again", wrongChoice, default);
            revision = third.Revision;
        }

        var result = await service.CompleteAsync(Learner(), open.Id, revision, "teacher-complete", default);
        Assert.True(result.IsCourseLesson);
        Assert.Null(result.Passed);
        if (submitQuiz)
            Assert.Equal(0m, result.ScorePercent);
        else
            Assert.Null(result.ScorePercent);
        var persisted = await service.GetResultAsync(Learner(), open.Id, default);
        Assert.Equal(submitQuiz ? new int?[] { 0, 1, 0 } : [], persisted.QuizAttempts!.Select(attempt => attempt.EarnedPoints));
    }

    [Fact]
    public async Task StartResumeReturnsSameSessionAndRecordsKey()
    {
        var store = ReadyStore();
        var service = Service(store);
        var first = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var second = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal("Study", second.Mode);
        Assert.Single(store.Sessions);
        // Resume commits once: it records the new request key.
        Assert.Equal(2, store.Commits);
        Assert.Equal(2, store.Requests.Count);
    }

    [Fact]
    public async Task StartForceNewAbandonsOldSession()
    {
        var store = ReadyStore();
        var service = Service(store);
        var first = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var second = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Test", Guid.NewGuid().ToString(), true, default);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, store.Sessions.Count);
        Assert.Equal("Abandoned", store.Sessions.Single(s => s.Id == first.Id).Status.ToString());
        Assert.NotNull(store.Sessions.Single(s => s.Id == first.Id).EndedAt);
        Assert.Equal(2, store.Commits);
    }

    [Fact]
    public async Task StartSameRequestKeyReturnsSameSession()
    {
        var store = ReadyStore();
        var service = Service(store);
        var key = Guid.NewGuid().ToString();
        var first = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", key, false, default);
        var second = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", key, false, default);
        Assert.Equal(first.Id, second.Id);
        Assert.Single(store.Sessions);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task StartSameKeyDifferentModeReturns409()
    {
        var store = ReadyStore();
        var service = Service(store);
        var key = Guid.NewGuid().ToString();
        await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", key, false, default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.StartAsync(Learner(), EnrollmentId, Lesson1, "Test", key, false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.conflicting_request", ex.Code);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task StartResumeRecordsKeyThenDifferentLessonReturns409()
    {
        var store = ReadyStore();
        var service = Service(store);
        var first = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var resumeKey = Guid.NewGuid().ToString();
        var resumed = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", resumeKey, false, default);
        Assert.Equal(first.Id, resumed.Id);
        Assert.Contains(store.Requests, r => r.RequestKey == resumeKey && r.SessionId == first.Id);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.StartAsync(Learner(), EnrollmentId, Lesson2, "Practice", resumeKey, false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.conflicting_request", ex.Code);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task StartDifferentModeReturns409UntilForceNew()
    {
        var store = ReadyStore();
        var service = Service(store);
        var first = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.StartAsync(Learner(), EnrollmentId, Lesson1, "Practice", Guid.NewGuid().ToString(), false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.session_mode_conflict", ex.Code);
        Assert.Single(store.Sessions);
        Assert.Equal(1, store.Commits);
        var restarted = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Practice", Guid.NewGuid().ToString(), true, default);
        Assert.NotEqual(first.Id, restarted.Id);
        Assert.Equal("Practice", restarted.Mode);
        Assert.Equal("Abandoned", store.Sessions.Single(s => s.Id == first.Id).Status.ToString());
    }

    [Fact]
    public async Task StartKeyCommittedBetweenLookupsTakesPrecedenceOverModeConflict()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Test,
            "Greetings", "Say hello", "race-key", "hash", 80m, Guid.NewGuid(), Now);
        store.Sessions.Add(winner);
        // First key lookup sees nothing; open lookup then sees the winner.
        store.RaceRequest = SessionStartRequest.Create(Guid.NewGuid(), EnrollmentId, "race-key",
            winner.Id, PayloadHash(Lesson1, "Test", false), Now);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", "race-key", false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.conflicting_request", ex.Code);
        Assert.Equal(0, store.Commits);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task StartCommitRequestKeyConflictReturnsRecordedSession()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Study,
            "Greetings", "Say hello", Guid.NewGuid().ToString(), "hash", 80m, Guid.NewGuid(), Now);
        store.Sessions.Add(winner);
        store.RaceWinner = winner;
        // A concurrent request with the same key committed first; its
        // recorded answer has the same payload hash as this request.
        store.RaceRequest = SessionStartRequest.Create(Guid.NewGuid(), EnrollmentId, "race-key", winner.Id, PayloadHash(Lesson1, "Study", false), Now);
        store.CommitFailure = new UseCaseException(409, "learning.request_key_conflict", "The same request key was used concurrently.");
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", "race-key", false, default);
        Assert.Equal(winner.Id, dto.Id);
        Assert.Equal(1, store.Commits);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task StartCommitRequestKeyConflictDifferentPayloadReturns409()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Study,
            "Greetings", "Say hello", Guid.NewGuid().ToString(), "hash", 80m, Guid.NewGuid(), Now);
        store.Sessions.Add(winner);
        store.RaceWinner = winner;
        store.RaceRequest = SessionStartRequest.Create(Guid.NewGuid(), EnrollmentId, "race-key", winner.Id, "different-payload", Now);
        store.CommitFailure = new UseCaseException(409, "learning.request_key_conflict", "The same request key was used concurrently.");
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", "race-key", false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.conflicting_request", ex.Code);
    }

    [Fact]
    public async Task StartCommitConflictRecordsLoserKey()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Study,
            "Greetings", "Say hello", Guid.NewGuid().ToString(), "hash", 80m, Guid.NewGuid(), Now);
        store.Sessions.Add(winner);
        store.RaceWinner = winner;
        store.CommitFailure = new UseCaseException(409, "learning.session_exists", "A session is already open for this lesson.");
        var key = Guid.NewGuid().ToString();
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", key, false, default);
        Assert.Equal(winner.Id, dto.Id);
        Assert.Contains(store.Requests, r => r.RequestKey == key && r.SessionId == winner.Id);
        // Retrying the loser's key now returns the same winner session.
        var retry = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", key, false, default);
        Assert.Equal(winner.Id, retry.Id);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task StartCommitConflictDifferentModeReturns409()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Test,
            "Greetings", "Say hello", Guid.NewGuid().ToString(), "hash", 80m, Guid.NewGuid(), Now);
        store.Sessions.Add(winner);
        store.RaceWinner = winner;
        store.CommitFailure = new UseCaseException(409, "learning.session_exists", "A session is already open for this lesson.");
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default));
        Assert.Equal(409, ex.Status);
        Assert.Equal("learning.session_mode_conflict", ex.Code);
        Assert.Equal("Test", ex.Details?["existingMode"]?.ToString());
        Assert.Single(store.Sessions);
        Assert.Empty(store.Requests);
    }

    [Fact]
    public async Task StartCommitConflictReturnsWinnerSession()
    {
        var store = ReadyStore();
        var winner = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Study,
            "Greetings", "Say hello", Guid.NewGuid().ToString(), "hash", 80m, Guid.NewGuid(), Now);
        // The concurrent start commits between the first open-session
        // lookup (null) and this request's commit, which then fails with
        // learning.session_exists; the retry lookup finds the winner.
        store.Sessions.Add(winner);
        store.RaceWinner = winner;
        store.CommitFailure = new UseCaseException(409, "learning.session_exists", "A session is already open for this lesson.");
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        Assert.Equal(winner.Id, dto.Id);
        // Two commits: the failed create, then the recording of the loser's
        // key against the winner (round-2 fix).
        Assert.Equal(2, store.Commits);
        Assert.Single(store.Sessions);
    }

    [Fact]
    public async Task GetOwnSessionReturnsDto()
    {
        var store = ReadyStore();
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var found = await Service(store).GetAsync(Learner(), dto.Id, default);
        Assert.Equal(dto.Id, found.Id);
        Assert.Equal("Greetings", found.LessonTitle);
    }

    [Fact]
    public async Task GetOtherLearnerSessionReturns404()
    {
        var store = ReadyStore();
        var dto = await Service(store).StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).GetAsync(new Actor(OtherId, new HashSet<string>()), dto.Id, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
    }

    [Fact]
    public async Task Incomplete_onboarding_blocks_start_and_read_existing_session()
    {
        var store = ReadyStore();
        var service = Service(store);
        var session = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", Guid.NewGuid().ToString(), false, default);
        var commits = store.Commits;
        store.HasProfile = false;
        var start = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.StartAsync(Learner(), EnrollmentId, Lesson1, "Practice", Guid.NewGuid().ToString(), true, default));
        var read = await Assert.ThrowsAsync<UseCaseException>(() => service.GetAsync(Learner(), session.Id, default));
        Assert.Equal("profile.onboarding_required", start.Code);
        Assert.Equal(403, start.Status);
        Assert.Equal("profile.onboarding_required", read.Code);
        Assert.Equal(403, read.Status);
        Assert.Equal(commits, store.Commits);
        Assert.Single(store.Sessions);
        Assert.Equal(SessionStatus.Active, store.Sessions[0].Status);
    }

    [Theory]
    [InlineData("Study")]
    [InlineData("Practice")]
    [InlineData("Test")]
    public async Task StartPinsMixedActivitiesAndReturnsSafeFirstActivity(string mode)
    {
        var store = ReadyStore();
        var service = Service(store);
        var dto = await service.StartAsync(Learner(), EnrollmentId, Lesson1, mode, "snapshot-key", false, default);
        var saved = Assert.Single(store.Sessions);
        var blocks = store.Course!.Lessons.Single(l => l.Id == Lesson1).Blocks.OrderBy(b => b.Position).ToArray();
        Assert.Equal(blocks.Select(b => b.Id), saved.Activities.Select(a => a.BlockId));
        Assert.Equal(new[] { 1, 2, 3, 4 }, saved.Activities.Select(a => a.Position));
        Assert.Equal(new[] { 0, 5, 0, 3 }, saved.Activities.Select(a => a.MaxPoints));
        Assert.Equal(new[] { false, true, false, false }, saved.Activities.Select(a => a.Required));
        Assert.Equal(blocks[1].Exercise!.AnswerJson, saved.Activities[1].AnswerJson);
        Assert.Equal("mcq/1", saved.Activities[1].EvaluatorVersion);
        Assert.Equal(blocks[1].Payload, saved.Activities[1].Payload);
        Assert.Equal(1, dto.SnapshotVersion);
        Assert.Equal(4, dto.ActivityCount);
        Assert.Equal(saved.Revision, dto.Revision);
        Assert.Null(dto.PausedAt);
        Assert.Equal(120, dto.ModeSettings!.IdleTimeoutSeconds);
        Assert.Equal("LatestValidFinal", dto.ModeSettings.AttemptSelection);
        Assert.Equal("Say hello", dto.CurrentActivity!.Payload.GetProperty("text").GetString());
        var exerciseDto = SessionActivityDto.FromActivity(saved.Activities[1]);
        var json = System.Text.Json.JsonSerializer.Serialize(exerciseDto);
        Assert.DoesNotContain("SECRET", json);
        Assert.DoesNotContain("correct", json);
        Assert.DoesNotContain("RUBRIC", json);
        Assert.Equal("Hello", exerciseDto.Payload.GetProperty("options")[0].GetProperty("text").GetString());
        var replay = await service.StartAsync(Learner(), EnrollmentId, Lesson1, mode, "snapshot-key", false, default);
        var read = await service.GetAsync(Learner(), dto.Id, default);
        Assert.Equal(dto.CurrentActivity.BlockId, replay.CurrentActivity!.BlockId);
        Assert.Equal(dto.CurrentActivity.BlockId, read.CurrentActivity!.BlockId);
        var restarted = await service.StartAsync(Learner(), EnrollmentId, Lesson1, mode, "restart-key", true, default);
        Assert.NotEqual(dto.Id, restarted.Id);
        Assert.Equal(SessionStatus.Abandoned, saved.Status);
        Assert.Equal(4, saved.Activities.Count);
        Assert.Equal(blocks[1].Exercise!.AnswerJson, saved.Activities[1].AnswerJson);
    }

    [Theory]
    [InlineData("fill-blank/1")]
    [InlineData("typing/1")]
    public void NonMcqProjectionDoesNotExposeAuthoredExtraProperties(string schema)
    {
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Course", ProficiencyLevel.A1, Guid.NewGuid());
        var lessonId = Guid.NewGuid();
        course.AddLesson(lessonId, "Lesson", "Instruction", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        var fill = schema == "fill-blank/1";
        course.AddExercise(lessonId, fill ? ExerciseType.FillBlank : ExerciseType.Typing,
            """{"prompt":"Say ___","expected":"LEAK","rubric":"LEAK","feedback":"LEAK"}""",
            fill ? """{"acceptedAnswers":[["ANSWER_SECRET"]]}""" : """{"expected":"ANSWER_SECRET"}""",
            "FEEDBACK_SECRET", 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var lesson = course.Lessons.Single();
        var session = Session.CreateFromLesson(Guid.NewGuid(), Guid.NewGuid(), course, lesson, SessionMode.Test,
            "key", "hash", 72m, ThresholdSource.Lesson, Guid.NewGuid(), Now);
        var dto = SessionActivityDto.FromActivity(session.Activities[1]);
        Assert.Equal(schema, dto.SchemaVersion);
        Assert.Equal("Say ___", dto.Payload.GetProperty("prompt").GetString());
        Assert.Single(dto.Payload.EnumerateObject());
        Assert.DoesNotContain("LEAK", System.Text.Json.JsonSerializer.Serialize(dto));
        Assert.DoesNotContain("SECRET", System.Text.Json.JsonSerializer.Serialize(dto));
        Assert.Equal(72m, session.EffectivePassThreshold);
        Assert.Equal(ThresholdSource.Lesson, session.ThresholdSource);
    }

    [Fact]
    public void LegacyProjectionUsesOnlySavedText()
    {
        var session = Session.Create(Guid.NewGuid(), EnrollmentId, VersionId, Lesson1, SessionMode.Study,
            "Old title", "Old instruction", "legacy-key", "hash", 80, Guid.NewGuid(), Now);
        var dto = SessionDto.FromSession(session);
        Assert.Null(dto.SnapshotVersion);
        Assert.Null(dto.ModeSettings);
        Assert.Null(dto.CurrentActivity!.BlockId);
        Assert.Equal("Old title", dto.LessonTitle);
        Assert.Equal("Old instruction", dto.CurrentActivity.Payload.GetProperty("text").GetString());
        Assert.Empty(session.Activities);
    }

    [Theory]
    [InlineData(119999, "Active")]
    [InlineData(120000, "Paused")]
    [InlineData(120001, "Paused")]
    public async Task ReadEnforcesIdleWithoutRefreshingLastActivity(int elapsed, string expected)
    {
        var store = ReadyStore();
        var clock = new TestClock(Now);
        var service = Service(store, clock);
        var started = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Study", "idle-key", false, default);
        clock.Now = Now.AddMilliseconds(elapsed);
        var observed = await service.GetAsync(Learner(), started.Id, default);
        Assert.Equal(expected, observed.Status);
        Assert.Equal(Now, observed.LastActivityAt);
        Assert.Equal(expected == "Paused" ? Now.AddSeconds(120) : (DateTimeOffset?)null, observed.PausedAt);
        Assert.Equal(expected == "Paused" ? 2 : 1, store.Commits);
    }

    [Fact]
    public async Task PauseResumeAreOwnedRevisionCheckedAndExplicit()
    {
        var store = ReadyStore();
        var clock = new TestClock(Now);
        var service = Service(store, clock);
        var started = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Test", "start-key", false, default);
        clock.Now = Now.AddSeconds(5);
        var foreign = await Assert.ThrowsAsync<UseCaseException>(() => service.PauseAsync(
            new Actor(OtherId, new HashSet<string>()), started.Id, started.Revision, default));
        Assert.Equal(404, foreign.Status);
        var paused = await service.PauseAsync(Learner(), started.Id, started.Revision, default);
        Assert.Equal("Paused", paused.Status);
        Assert.NotEqual(started.Revision, paused.Revision);
        Assert.Equal(Now, paused.LastActivityAt);
        var stale = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.ResumeAsync(Learner(), started.Id, started.Revision, default));
        Assert.Equal("learning.session_concurrent_update", stale.Code);
        clock.Now = Now.AddMinutes(10);
        var replay = await service.StartAsync(Learner(), EnrollmentId, Lesson1, "Test", "start-key", false, default);
        Assert.Equal("Paused", replay.Status);
        var resumed = await service.ResumeAsync(Learner(), started.Id, paused.Revision, default);
        Assert.Equal("Active", resumed.Status);
        Assert.Equal(clock.Now, resumed.LastActivityAt);
        Assert.Equal(started.Id, resumed.Id);
        Assert.Equal(started.LessonInstruction, resumed.LessonInstruction);
        Assert.Equal(started.Cursor, resumed.Cursor);
        Assert.Equal(started.EffectivePassThreshold, resumed.EffectivePassThreshold);
        Assert.Null(resumed.PausedAt);
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static Store ReadyStore()
    {
        var store = new Store { Course = PublishedCourse() };
        store.Enrollments.Add(Enrollment.Create(EnrollmentId, LearnerId, VersionId, Guid.NewGuid(), Now));
        return store;
    }

    private static CourseVersion PublishedCourse()
    {
        var course = CourseVersion.Create(Guid.NewGuid(), VersionId, Guid.NewGuid(), "Travel", ProficiencyLevel.A1, Guid.NewGuid());
        course.AddLesson(Lesson1, "Greetings", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.AddLesson(Lesson2, "Farewells", "Say goodbye", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(Lesson1, ExerciseType.Mcq,
            """{"prompt":"Choose a greeting","options":[{"id":"a","text":"Hello","correct":true},{"id":"b","text":"Bye"}],"answer":"SECRET"}""",
            """{"correctOptionIds":["a"]}""", "RUBRIC_SECRET", 5, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddInstructionBlock(Lesson1, "Continue", Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(Lesson1, ExerciseType.Typing,
            """{"prompt":"Type a word"}""", """{"expected":"ANSWER_SECRET"}""",
            null, 3, false, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(Lesson2, ExerciseType.Quiz,
            """{"prompt":"Farewell","questions":[{"id":"farewell","prompt":"Choose a farewell","options":[{"id":"a","text":"Bye"},{"id":"b","text":"Hi"},{"id":"c","text":"Hello"},{"id":"d","text":"Good morning"}]}]}""",
            """{"answers":[{"questionId":"farewell","optionId":"a"}]}""", null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Approve(Guid.NewGuid(), Guid.NewGuid(), Now);
        course.Publish(Guid.NewGuid(), Now, Guid.NewGuid());
        return course;
    }

    private static string PayloadHash(Guid lessonId, string mode, bool forceNew)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}|{forceNew}"))).ToLowerInvariant();
    }

    private static SessionUseCases Service(Store store, TimeProvider? clock = null) =>
        new(store, store, store, store, store, clock ?? new TestClock(Now), new LearnerOnboarding(store), store, store, new CourseVersionAccess(store));

    private sealed class Store : ISessionRepository, ISessionQueries, IEnrollmentRepository, ICourseRepository,
        IUnitOfWork, ILearningProfileRepository, ILessonCompletionUnitOfWork, IStudyActivityCommit, ICourseVersionAccess
    {
        Task ILessonCompletionUnitOfWork.CommitAsync(Guid learnerId, Session completed, ObservedStudyInterval? interval, CancellationToken ct) => CommitAsync(ct);
        Task IStudyActivityCommit.CommitAsync(Guid learnerId, Session session, ObservedStudyInterval? interval, DateTimeOffset at, CancellationToken ct) => CommitAsync(ct);
        public Task<bool> IsBlockedAsync(Guid courseVersionId, CancellationToken ct) => Task.FromResult(false);
        public bool HasProfile { get; set; } = true;
        Task<LearningProfile?> ILearningProfileRepository.FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(HasProfile);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public void Add(LearningProfile profile) => throw new NotSupportedException();

        public CourseVersion? Course { get; set; }
        public bool AcademicTeacher { get; set; }
        public List<Enrollment> Enrollments { get; } = new();
        public List<Session> Sessions { get; } = new();
        public List<SessionStartRequest> Requests { get; } = new();
        public Session? RaceWinner { get; set; }
        public SessionStartRequest? RaceRequest { get; set; }
        private int _findOpenCalls;
        private int _findRequestCalls;
        private readonly List<Session> _pending = new();
        private readonly List<SessionStartRequest> _pendingRequests = new();
        public UseCaseException? CommitFailure { get; set; }
        public int Commits { get; private set; }

        public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Course?.Id == id ? Course : null);
        public Task<int?> FindLatestOwnedVersionNumberAsync(Guid courseId, Guid authorId, CancellationToken ct) => throw new NotSupportedException();
        void ICourseRepository.Add(CourseVersion course) => Course = course;
        Task<Enrollment?> IEnrollmentRepository.FindAsync(Guid userId, Guid courseVersionId, CancellationToken ct) =>
            Task.FromResult(Enrollments.SingleOrDefault(e => e.UserId == userId && e.CourseVersionId == courseVersionId));
        Task<Enrollment?> IEnrollmentRepository.FindByIdAsync(Guid enrollmentId, CancellationToken ct) =>
            Task.FromResult(Enrollments.SingleOrDefault(e => e.Id == enrollmentId));
        void IEnrollmentRepository.Add(Enrollment enrollment) => Enrollments.Add(enrollment);
        public Task<ScoringPolicyPin> ReadActiveScoringPolicyAsync(CancellationToken ct) => Task.FromResult(new ScoringPolicyPin(Guid.Parse("86df126a-470f-4d41-9a40-14c5a088ab17"), 80m));
        public Task<bool> IsAcademicTeacherAsync(Guid authorId, CancellationToken ct) =>
            Task.FromResult(AcademicTeacher && Course?.AuthorId == authorId);
        public Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct) =>
            Task.FromResult(_findOpenCalls++ == 0 && RaceWinner is not null
                ? null
                : Sessions.SingleOrDefault(s => s.EnrollmentId == enrollmentId && s.LessonId == lessonId && s.EndedAt == null));
        public Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct) =>
            Task.FromResult(Sessions.SingleOrDefault(s => s.Id == sessionId));
        public Task<SessionStartRequest?> FindRequestAsync(Guid enrollmentId, string requestKey, CancellationToken ct) =>
            Task.FromResult(_findRequestCalls++ == 0
                ? null
                : (RaceRequest ?? Requests.SingleOrDefault(r => r.EnrollmentId == enrollmentId && r.RequestKey == requestKey)));
        public void Add(Session session) => _pending.Add(session);
        public void AddRequest(SessionStartRequest request) => _pendingRequests.Add(request);
        public Task<Guid?> FindOwnedVersionIdAsync(Guid sessionId, Guid userId, CancellationToken ct) =>
            Task.FromResult(Sessions
                .Where(s => s.Id == sessionId)
                .Join(Enrollments, s => s.EnrollmentId, e => e.Id, (s, e) => new { s, e.UserId })
                .Where(x => x.UserId == userId)
                .Select(x => (Guid?)x.s.CourseVersionId)
                .SingleOrDefault());
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            if (CommitFailure is not null)
            {
                // One-shot: the race happens once; the retry commit that
                // records the loser's key must succeed. A failed commit
                // rolls back everything pending, like the real transaction.
                var failure = CommitFailure;
                CommitFailure = null;
                _pending.Clear();
                _pendingRequests.Clear();
                throw failure;
            }
            Sessions.AddRange(_pending);
            _pending.Clear();
            Requests.AddRange(_pendingRequests);
            _pendingRequests.Clear();
            return Task.CompletedTask;
        }

        // Sessions never reorder; required only by the shared IUnitOfWork.
        public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => Task.CompletedTask;
    }
}
