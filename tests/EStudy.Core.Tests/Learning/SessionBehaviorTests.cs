using EStudy.Application.Learning;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal static class SessionBehaviorTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;
    private static readonly Guid ExerciseId = Guid.NewGuid();
    private const string Response = """{"text":"hello"}""";
    private static readonly string Hash = new('a', 64);

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Session behavior",
            (
                "A saved instruction remains the current activity for a legacy session",
                () => Sync(LegacyInstruction)
            ),
            (
                "Required instructions gate completion before any score or revision is written",
                () => Sync(Acknowledgment)
            ),
            (
                "A validated answer respects the current revision and replays its original receipt",
                () => Sync(ReplayAndRevision)
            ),
            (
                "A different snapshot never receives another exercise's grade",
                () => Sync(SnapshotIsolation)
            ),
            (
                "Invalid answers leave the idle transition untouched and valid answers pause at the deadline",
                () => Sync(IdleBoundary)
            ),
            (
                "A reveal removes credit from subsequent attempts and completion",
                () => Sync(Reveal)
            ),
            ("Course quizzes are optional and only count when attempted", () =>
                Sync(CourseQuizzes)
            )
        );

    private static void LegacyInstruction()
    {
        var session = Session.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            SessionMode.Study,
            "Legacy",
            "Original instruction",
            "  start  ",
            "hash",
            80,
            Guid.NewGuid(),
            Start
        );
        var view = SessionDto.FromSession(session);
        Equal("start", session.StartRequestKey);
        Equal(1, view.ActivityCount);
        Equal(
            "Original instruction",
            view.CurrentActivity!.Payload.GetProperty("text").GetString()
        );
        Equal<Guid?>(null, view.Activities!.Single().BlockId);
    }

    private static void Acknowledgment()
    {
        var session = Create(quiz: true, requireAcknowledgment: true);
        var revision = session.Revision;
        Reject("learning.required_activity_incomplete", () =>
            session.Complete(revision, "complete", Guid.NewGuid(), Start)
        );
        Equal(revision, session.Revision);
        Equal<SessionCompletion?>(null, session.Completion);
        var block = session.Activities.Single(activity =>
            activity.RequiresAcknowledgment
        );
        session.AcknowledgeInstruction(
            block.BlockId,
            revision,
            "acknowledge",
            Guid.NewGuid(),
            Start
        );
        session.Complete(
            session.Revision,
            "complete",
            Guid.NewGuid(),
            Start.AddSeconds(1)
        );
        Equal(SessionStatus.Completed, session.Status);
    }

    private static void ReplayAndRevision()
    {
        var session = Create();
        var answer = session.ValidateAnswerForSubmission(
            ExerciseId,
            session.Revision,
            Response
        );
        Equal(0, session.AnswerSubmissions.Count);
        Equal(Start, session.LastActivityAt);
        var saved = Submit(session, answer);
        Equal(10, saved.Submission!.EarnedPoints);
        Equal(ExerciseId, saved.Submission.ExerciseId);
        Equal(session.Id, saved.Submission.SessionId);
        Equal(
            session
                .Activities.Single(activity =>
                    activity.ExerciseId == ExerciseId
                )
                .BlockId,
            saved.Submission.BlockId
        );
        Equal("Feedback", saved.Submission.Feedback);
        var replay = Submit(session, answer);
        Equal(true, replay.Replayed);
        Equal(saved.Submission, replay.Submission);
        Reject("learning.session_concurrent_update", () =>
            Submit(session, answer, "other")
        );
        Equal(1, session.AnswerSubmissions.Count);
        var view = SessionDto.FromSession(session);
        Equal(2, view.ActivityCount);
        Equal(view.Activities!.First().BlockId, view.CurrentActivity!.BlockId);
    }

    private static void SnapshotIsolation()
    {
        var initial = Create();
        var answer = initial.ValidateAnswerForSubmission(
            ExerciseId,
            initial.Revision,
            Response
        );
        var other = Create(expected: "bye", revision: initial.Revision);
        var saved = Submit(other, answer);
        Equal(false, saved.Submission!.IsCorrect);
        Equal(0, saved.Submission.EarnedPoints);
        Equal(other.Id, saved.Submission.SessionId);
        Equal(0, initial.AnswerSubmissions.Count);
    }

    private static void IdleBoundary()
    {
        var session = Create();
        var revision = session.Revision;
        var deadline = Start.AddSeconds(120);
        SubmitAnswerOutcome Answer(string json) =>
            session.SubmitAnswer(
                ExerciseId,
                revision,
                "answer",
                Hash,
                json,
                Guid.NewGuid(),
                Guid.NewGuid(),
                deadline
            );
        Reject("learning.invalid_answer", () => Answer("{}"));
        Equal(SessionStatus.Active, session.Status);
        Equal(revision, session.Revision);
        Equal(true, Answer(Response).IdlePaused);
        Equal<DateTimeOffset?>(deadline, session.PausedAt);
        Equal(0, session.AnswerSubmissions.Count);
        Equal<AnswerSubmission?>(
            null,
            session.FindAnswerReplay("answer", Hash)
        );
    }

    private static void Reveal()
    {
        var session = Create();
        session.UseAssistance(
            ExerciseId,
            AssistanceKind.Reveal,
            session.Revision,
            "reveal",
            Guid.NewGuid(),
            Start
        );
        var answer = session.ValidateAnswerForSubmission(
            ExerciseId,
            session.Revision,
            Response
        );
        var saved = Submit(session, answer).Submission!;
        Equal(true, saved.IsCorrect);
        Equal(true, saved.Revealed);
        Equal(0, saved.EarnedPoints);
        session.Complete(
            session.Revision,
            "complete",
            Guid.NewGuid(),
            Start.AddSeconds(2)
        );
        Equal(0m, session.Completion!.EarnedPoints);
        Equal<bool?>(false, session.Completion.Passed);
        Equal(false, session.IsPerfect);
    }

    private static void CourseQuizzes()
    {
        var skipped = Create(quiz: true);
        skipped.Complete(skipped.Revision, "complete", Guid.NewGuid(), Start);
        Equal(0m, skipped.Completion!.MaxPoints);
        Equal<decimal?>(null, skipped.Completion.ScorePercent);
        var attempted = Create(quiz: true);
        Reject("learning.assistance_not_allowed", () =>
            attempted.ValidateAssistance(
                ExerciseId,
                AssistanceKind.Reveal,
                attempted.Revision
            )
        );
        Submit(
            attempted,
            attempted.ValidateAnswerForSubmission(
                ExerciseId,
                attempted.Revision,
                """{"selectedOptionIds":["a"]}"""
            )
        );
        attempted.Complete(
            attempted.Revision,
            "complete",
            Guid.NewGuid(),
            Start.AddSeconds(2)
        );
        Equal(1m, attempted.Completion!.MaxPoints);
        Equal<decimal?>(100m, attempted.Completion.ScorePercent);
        Equal<bool?>(null, attempted.Completion.Passed);
    }

    private static Session Create(
        string expected = "hello",
        Guid? revision = null,
        bool quiz = false,
        bool requireAcknowledgment = false
    )
    {
        var version = CourseVersion.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Test course",
            ProficiencyLevel.A1,
            Guid.NewGuid()
        );
        var lessonId = Guid.NewGuid();
        version.AddLesson(
            lessonId,
            "Lesson",
            "Instruction",
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        if (requireAcknowledgment)
            version.AddInstructionBlock(
                lessonId,
                "Read before proceeding",
                Guid.NewGuid(),
                Guid.NewGuid(),
                true
            );
        version.AddExercise(
            lessonId,
            quiz ? ExerciseType.Quiz : ExerciseType.Typing,
            quiz
                ? """{"prompt":"Quiz","questions":[{"id":"q","prompt":"Choose","options":[{"id":"a","text":"Hello"},{"id":"b","text":"Bye"}]}]}"""
                : """{"prompt":"Type hello"}""",
            quiz
                ? """{"answers":[{"questionId":"q","optionId":"a"}]}"""
                : $$"""{"expected":"{{expected}}"}""",
            "Feedback",
            quiz ? 1 : 10,
            true,
            Guid.NewGuid(),
            Guid.NewGuid(),
            ExerciseId
        );
        return Session.CreateFromLesson(
            Guid.NewGuid(),
            Guid.NewGuid(),
            version,
            version.Lessons.Single(),
            SessionMode.Study,
            "start",
            "hash",
            80,
            ThresholdSource.Global,
            revision ?? Guid.NewGuid(),
            Start,
            courseLesson: quiz
        );
    }

    private static SubmitAnswerOutcome Submit(
        Session session,
        SessionAnswer answer,
        string key = "answer"
    ) =>
        session.SubmitAnswer(
            answer,
            key,
            Hash,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Start.AddSeconds(1)
        );

    private static void Reject(string code, Action action)
    {
        try
        {
            action();
        }
        catch (DomainException error)
        {
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException($"Expected {code}.");
    }
}
