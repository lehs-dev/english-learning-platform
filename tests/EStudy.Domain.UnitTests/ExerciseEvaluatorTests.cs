using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.UnitTests;

public sealed class ExerciseEvaluatorTests
{
    private const string McqPrompt = """{"prompt":"Choose","options":[{"id":"a","text":"A"},{"id":"b","text":"B"},{"id":"c","text":"C"}]}""";
    private const string McqRubric = """{"correctOptionIds":["a","b"]}""";
    private const string FillPrompt = """{"prompt":"___ and ___"}""";
    private const string FillRubric = """{"acceptedAnswers":[["café","coffee"],["tea"]]}""";
    private const string TypingPrompt = """{"prompt":"Type it"}""";
    private const string TypingRubric = """{"expected":"Tiếng Việt!"}""";

    [Theory]
    [InlineData("""{"selectedOptionIds":["b","a"]}""", true)]
    [InlineData("""{"selectedOptionIds":["a"]}""", false)]
    [InlineData("""{"selectedOptionIds":["a","b","c"]}""", false)]
    public void Mcq_scores_exact_set(string response, bool correct) =>
        AssertGrade("mcq/1", McqPrompt, McqRubric, response, correct);

    [Theory]
    [InlineData("""{"answers":[" cafe\u0301 ","tea"]}""", true)]
    [InlineData("""{"answers":["coffee","\t tea\n"]}""", true)]
    [InlineData("""{"answers":["cafe","tea"]}""", false)]
    [InlineData("""{"answers":["tea","coffee"]}""", false)]
    public void Fill_blank_uses_order_and_accepted_alternatives(string response, bool correct) =>
        AssertGrade("fill-blank/1", FillPrompt, FillRubric, response, correct);

    [Theory]
    [InlineData("""{"text":"  Tie\u0302\u0301ng\u00a0  Vie\u0323\u0302t!\t"}""", true)]
    [InlineData("""{"text":"Tiếng Việt!"}""", true)]
    [InlineData("""{"text":"tiếng Việt!"}""", false)]
    [InlineData("""{"text":"Tieng Viet!"}""", false)]
    [InlineData("""{"text":"Tiếng Việt"}""", false)]
    public void Typing_normalizes_nfc_whitespace_but_preserves_meaning(string response, bool correct) =>
        AssertGrade("typing/1", TypingPrompt, TypingRubric, response, correct);

    [Theory]
    [InlineData("""{"text":"  TIE\u0302\u0301NG\u00a0  Vie\u0323\u0302t; : ?\t"}""", true)]
    [InlineData("""{"text":"tiếng Việt"}""", true)]
    [InlineData("""{"text":"tiếng Việt,"}""", true)]
    [InlineData("""{"text":"Tieng Viet!"}""", false)]
    [InlineData("""{"text":"Tiếng: Việt"}""", false)]
    public void Academic_typing_normalizes_case_whitespace_and_final_punctuation(string response, bool correct) =>
        AssertGrade("typing/2", TypingPrompt, TypingRubric, response, correct);

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("""{"selectedOptionIds":[]}""")]
    [InlineData("""{"selectedOptionIds":["a","a"]}""")]
    [InlineData("""{"selectedOptionIds":["missing"]}""")]
    [InlineData("""{"selectedOptionIds":["A"]}""")]
    [InlineData("""{"selectedOptionIds":[1]}""")]
    [InlineData("""{"selectedOptionIds":["a"],"selectedOptionIds":["b"]}""")]
    [InlineData("""{"selectedOptionIds":["a"],"correct":true}""")]
    public void Malformed_mcq_is_not_a_wrong_attempt(string response) =>
        Assert.Equal("learning.invalid_answer", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate("mcq/1", McqPrompt, McqRubric, 5, response)).Code);

    [Theory]
    [InlineData("""{"answers":["coffee"]}""")]
    [InlineData("""{"answers":["wrong",null]}""")]
    [InlineData("""{"answers":["wrong"," "]}""")]
    public void Malformed_fill_is_rejected_even_after_wrong_blank(string response) =>
        Assert.Equal("learning.invalid_answer", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate("fill-blank/1", FillPrompt, FillRubric, 5, response)).Code);

    [Theory]
    [InlineData("""{"text":null}""")]
    [InlineData("""{"text":42}""")]
    [InlineData("""{"text":" "}""")]
    public void Malformed_typing_is_rejected(string response) =>
        Assert.Equal("learning.invalid_answer", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate("typing/1", TypingPrompt, TypingRubric, 5, response)).Code);

    [Fact]
    public void Unknown_version_does_not_fall_back() =>
        Assert.Equal("learning.unsupported_evaluator", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate("typing/99", TypingPrompt, TypingRubric, 5, """{"text":"Tiếng Việt!"}""")).Code);

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"correctOptionIds":["missing"]}""")]
    public void Invalid_rubric_is_not_scored(string rubric) =>
        Assert.Equal("content.invalid_exercise", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate("mcq/1", McqPrompt, rubric, 5, """{"selectedOptionIds":["a"]}""")).Code);

    [Fact]
    public void Reveal_projects_only_display_answers_in_activity_order()
    {
        const string reverseMcqRubric = """{"correctOptionIds":["b","a"],"privateNote":"Hide this."}""";
        Assert.Equal(new[] { "A", "B" }, ExerciseEvaluator.RevealAnswer("mcq/1", McqPrompt, reverseMcqRubric));
        Assert.Equal(new[] { "café", "tea" }, ExerciseEvaluator.RevealAnswer("fill-blank/1", FillPrompt, FillRubric));
        Assert.Equal(new[] { "Tiếng Việt!" }, ExerciseEvaluator.RevealAnswer("typing/1", TypingPrompt, TypingRubric));
    }

    [Theory]
    [InlineData("typing/99", TypingPrompt, TypingRubric, "learning.unsupported_evaluator")]
    [InlineData("mcq/1", McqPrompt, """{"correctOptionIds":["missing"]}""", "content.invalid_exercise")]
    [InlineData("fill-blank/1", FillPrompt, """{"acceptedAnswers":[["café"],[]]}""", "content.invalid_exercise")]
    public void Reveal_fails_closed_when_version_or_rubric_is_invalid(string version, string prompt, string rubric, string code) =>
        Assert.Equal(code, Assert.Throws<DomainException>(() => ExerciseEvaluator.RevealAnswer(version, prompt, rubric)).Code);

    private static void AssertGrade(string version, string prompt, string rubric, string response, bool correct)
    {
        var result = ExerciseEvaluator.Evaluate(version, prompt, rubric, 5, response);
        Assert.Equal(version, result.EvaluatorVersion);
        Assert.Equal(correct, result.IsCorrect);
        Assert.Equal(correct ? 5 : 0, result.EarnedPoints);
        Assert.Equal(result, ExerciseEvaluator.Evaluate(version, prompt, rubric, 5, response));
    }
}
