using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Content;

internal static class ExerciseContractTests
{
    private const string Choice =
        """{"prompt":"Choose","options":[{"id":"a","text":"Hello"},{"id":"b","text":"Bye"}]}""";
    private const string Selected = """{"selectedOptionIds":["a"]}""";
    private const string Typing = """{"prompt":"Type"}""";
    private const string Expected = """{"expected":"Hello"}""";
    private const string Quiz =
        """{"prompt":"Quiz","questions":[{"id":"q","prompt":"Choose","options":[{"id":"a","text":"Hello"},{"id":"b","text":"Bye"}]}]}""";
    private const string Key =
        """{"answers":[{"questionId":"q","optionId":"a","explanation":"Private explanation"}]}""";

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Exercise contracts",
            (
                "Grading, display and duration agree on supported exercise versions",
                () => Sync(Supported)
            ),
            (
                "Unknown versions and invalid keys retain separate display and grading errors",
                () => Sync(Invalid)
            )
        );

    private static ActivityViewDto View(
        string version,
        string prompt,
        string rubric
    ) =>
        ActivityResponseMapper.Encode(
            Guid.NewGuid(),
            1,
            BlockType.Exercise,
            version,
            prompt,
            Guid.NewGuid(),
            version,
            rubric,
            1,
            true
        );

    private static void Supported()
    {
        void Check(
            string version,
            string prompt,
            string rubric,
            string response,
            int seconds
        )
        {
            var view = View(version, prompt, rubric);
            Equal(version.Split('/')[0], view.Type);
            Equal<int?>(seconds, PlanDurationV1.Activity(version));
            Equal(
                1,
                ExerciseEvaluator
                    .Evaluate(version, prompt, rubric, 1, response)
                    .EarnedPoints
            );
            Equal(
                "Hello",
                ExerciseEvaluator.RevealAnswer(version, prompt, rubric).Single()
            );
        }
        Check("mcq/1", Choice, """{"correctOptionIds":["a"]}""", Selected, 30);
        Check(
            "fill-blank/1",
            """{"prompt":"Say ___"}""",
            """{"acceptedAnswers":[["Hello"]]}""",
            """{"answers":["Hello"]}""",
            45
        );
        Check("typing/1", Typing, Expected, """{"text":"Hello"}""", 60);
        Check("typing/2", Typing, Expected, """{"text":"hello!"}""", 60);
        Check("quiz/1", Quiz, Key, Selected, 180);
        var json = JsonSerializer.Serialize(View("quiz/1", Quiz, Key));
        Equal(
            false,
            json.Contains("Private explanation", StringComparison.Ordinal)
        );
        Equal(
            false,
            json.Contains("optionId", StringComparison.OrdinalIgnoreCase)
        );
        Equal(
            false,
            JsonSerializer
                .Serialize(View("typing/2", Typing, Expected))
                .Contains("Hello", StringComparison.Ordinal)
        );
    }

    private static void Invalid()
    {
        void Reject(string version, string rubric, string code)
        {
            Equal("unsupported", View(version, Quiz, rubric).Type);
            try
            {
                ExerciseEvaluator.Evaluate(version, Quiz, rubric, 1, Selected);
                throw new InvalidOperationException(
                    "Invalid exercise was accepted."
                );
            }
            catch (DomainException error)
            {
                Equal(code, error.Code);
            }
        }
        Reject("quiz/99", Key, "learning.unsupported_evaluator");
        Reject("quiz/1", "{}", "content.invalid_exercise");
        Reject("typing/1", "{", "content.invalid_exercise");
        Equal<int?>(null, PlanDurationV1.Activity("quiz/99"));
    }
}
