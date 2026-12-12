using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;

public sealed class DraftPreviewTests
{
    private sealed class Reader(CourseVersion course) : IDraftPreviewReader
    {
        public int Reads { get; private set; }
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct)
        {
            Reads++;
            return Task.FromResult<CourseVersion?>(course.Id == id ? course : null);
        }
    }

    private static (CourseVersion Course, Actor Owner, Guid LessonId) Fixture()
    {
        var owner = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), owner.Id, "Preview", ProficiencyLevel.A1, Guid.NewGuid());
        var lesson = Guid.NewGuid();
        course.AddLesson(lesson, "Lesson", "Instruction", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.Mcq,
            """{"prompt":"Choose","options":[{"id":"a","text":"A","rubric":"NESTED_SECRET"},{"id":"b","text":"B"}],"answer":"PROMPT_SECRET"}""",
            """{"correctOptionIds":["b"]}""", "FEEDBACK_SECRET", 3, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.FillBlank, """{"prompt":"___ and ___"}""",
            """{"acceptedAnswers":[["FILL_SECRET"],["other"]]}""", "FEEDBACK_SECRET", 2, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.Typing, """{"prompt":"Type"}""",
            """{"expected":"TYPING_SECRET"}""", "FEEDBACK_SECRET", 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        return (course, owner, lesson);
    }

    [Fact]
    public async Task SafeProjectionAndRealSharedEvaluationForEveryTypeWithoutMutation()
    {
        var (course, owner, lesson) = Fixture();
        var revision = course.Revision;
        var service = new DraftPreviewUseCases(new Reader(course));
        var preview = await service.GetAsync(owner, course.Id, lesson, revision, default);
        Assert.Equal(new[] { "instruction", "mcq", "fill-blank", "typing" }, preview.Activities.Select(a => a.Type));
        Assert.Equal(2, preview.Activities[2].BlankCount);
        Assert.Equal(2, preview.Activities[1].Options!.Count);
        var json = JsonSerializer.Serialize(preview);
        foreach (var secret in new[] { "SECRET", "correctOptionIds", "acceptedAnswers", "expected", "rubric", "feedback" })
            Assert.DoesNotContain(secret, json, StringComparison.OrdinalIgnoreCase);
        var correct = new[] { """{"selectedOptionIds":["b"]}""", """{"answers":["FILL_SECRET","other"]}""", """{"text":"TYPING_SECRET"}""" };
        var wrong = new[] { """{"selectedOptionIds":["a"]}""", """{"answers":["wrong","other"]}""", """{"text":"wrong"}""" };
        for (var i = 0; i < correct.Length; i++)
        {
            var activity = preview.Activities[i + 1];
            var block = course.Lessons.Single().Blocks[i + 1];
            foreach (var (response, expected) in new[] { (correct[i], true), (wrong[i], false) })
            {
                using var input = JsonDocument.Parse(response);
                var result = await service.SubmitAsync(owner, course.Id, lesson, revision,
                    activity.ExerciseId!.Value, input.RootElement, default);
                var learnerEvaluator = ExerciseEvaluator.Evaluate(block.Exercise!.EvaluatorVersion,
                    block.Payload, block.Exercise.AnswerJson, block.Exercise.MaxPoints, response);
                Assert.True(result.Simulated);
                Assert.Equal(expected, result.Correct);
                Assert.Equal(learnerEvaluator.IsCorrect, result.Correct);
                Assert.Equal(learnerEvaluator.EarnedPoints, result.EarnedPoints);
                Assert.Equal("FEEDBACK_SECRET", result.Feedback);
            }
        }
        Assert.Equal(revision, course.Revision);
        Assert.Equal(PublicationStatus.Draft, course.Status);
    }

    [Fact]
    public async Task PermissionOwnerRevisionAndLockAreCheckedOnBothOperations()
    {
        var (course, owner, lesson) = Fixture();
        var reader = new Reader(course);
        var service = new DraftPreviewUseCases(reader);
        var foreign = new Actor(Guid.NewGuid(), owner.Permissions);
        var denied = new Actor(owner.Id, new HashSet<string>());
        var exercise = course.Lessons.Single().Blocks[1].Exercise!.Id;
        using var input = JsonDocument.Parse("{}");

        async Task AssertDenied(Actor actor, Guid revision, int status, string code)
        {
            var get = await Assert.ThrowsAsync<UseCaseException>(() => service.GetAsync(actor, course.Id, lesson, revision, default));
            var submit = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(actor, course.Id, lesson, revision, exercise, input.RootElement, default));
            Assert.Equal(status, get.Status);
            Assert.Equal(code, get.Code);
            Assert.Equal(status, submit.Status);
            Assert.Equal(code, submit.Code);
        }
        await AssertDenied(denied, course.Revision, 403, "access.denied");
        Assert.Equal(0, reader.Reads);
        await AssertDenied(foreign, course.Revision, 404, "content.not_found");
        await AssertDenied(owner, Guid.NewGuid(), 409, "content.stale_revision");
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        await AssertDenied(owner, course.Revision, 409, "content.not_editable");
    }

    [Fact]
    public void DraftAndPinnedActivityProjectionHaveIdenticalContract()
    {
        var (course, _, _) = Fixture();
        foreach (var block in course.Lessons.Single().Blocks)
        {
            var exercise = block.Exercise;
            var pinned = ActivityViewEncoder.Encode(block.Id, block.Position, block.Type,
                block.SchemaVersion, block.Payload, exercise?.Id, exercise?.EvaluatorVersion,
                exercise?.AnswerJson, exercise?.MaxPoints ?? 0, exercise?.Required ?? false);
            Assert.Equal(JsonSerializer.Serialize(ActivityViewEncoder.Encode(block)), JsonSerializer.Serialize(pinned));
        }
        var unknown = ActivityViewEncoder.Encode(Guid.NewGuid(), 1, BlockType.Exercise, "typing/999",
            """{"prompt":"PROMPT_SECRET"}""", Guid.NewGuid(), "typing/999", """{"expected":"ANSWER_SECRET"}""", 1, true);
        Assert.Equal("unsupported", unknown.Type);
        Assert.NotNull(unknown.Error);
        Assert.DoesNotContain("SECRET", JsonSerializer.Serialize(unknown));
    }

    [Fact]
    public async Task MalformedAnswerFailsClosedWithoutFeedback()
    {
        var (course, owner, lesson) = Fixture();
        var service = new DraftPreviewUseCases(new Reader(course));
        using var input = JsonDocument.Parse("{}");
        var exercise = course.Lessons.Single().Blocks[1].Exercise!.Id;
        var error = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(owner, course.Id, lesson, course.Revision, exercise, input.RootElement, default));
        Assert.Equal(400, error.Status);
        Assert.Equal("learning.invalid_answer", error.Code);
        Assert.DoesNotContain("SECRET", error.Message);
    }
}
