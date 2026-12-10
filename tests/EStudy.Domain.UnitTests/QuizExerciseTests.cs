using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.UnitTests;

public sealed class QuizExerciseTests
{
    private const string Prompt = """
        {"prompt":"Lesson quiz","questions":[
          {"id":"q1","prompt":"Choose a greeting","options":[{"id":"a","text":"Hi"},{"id":"b","text":"Bye"}]},
          {"id":"q2","prompt":"Choose a farewell","options":[{"id":"c","text":"Hello"},{"id":"d","text":"Goodbye"}]}
        ]}
        """;

    private const string Rubric = """
        {"answers":[{"questionId":"q1","optionId":"a","explanation":"Hi greets someone."},
          {"questionId":"q2","optionId":"d","explanation":"Goodbye ends a conversation."}]}
        """;

    [Theory]
    [InlineData("""{"selectedOptionIds":["a","d"]}""", 2)]
    [InlineData("""{"selectedOptionIds":["a","c"]}""", 1)]
    [InlineData("""{"selectedOptionIds":["b","c"]}""", 0)]
    public void Awards_one_point_per_matching_question(string response, int points)
    {
        var grade = ExerciseEvaluator.Evaluate(QuizExercise.Version, Prompt, Rubric, 2, response);
        Assert.Equal(points, grade.EarnedPoints);
        Assert.Equal(points == 2, grade.IsCorrect);
    }

    [Theory]
    [InlineData("""{"selectedOptionIds":["a"]}""")]
    [InlineData("""{"selectedOptionIds":["a","b"]}""")]
    [InlineData("""{"selectedOptionIds":["a","a","d"]}""")]
    [InlineData("""{"selectedOptionIds":["a","other"]}""")]
    public void Rejects_duplicate_missing_and_foreign_choices(string response) =>
        Assert.Equal("learning.invalid_answer", Assert.Throws<DomainException>(() =>
            ExerciseEvaluator.Evaluate(QuizExercise.Version, Prompt, Rubric, 2, response)).Code);

    [Fact]
    public void Review_uses_submitted_text_and_pinned_reference()
    {
        var review = ExerciseEvaluator.ReviewQuiz(Prompt, Rubric, """{"selectedOptionIds":["c","a"]}""");
        Assert.Collection(review,
            first => Assert.Equal(new QuizReview("Choose a greeting", "Hi", "Hi", "Hi greets someone.", true), first),
            second => Assert.Equal(new QuizReview("Choose a farewell", "Hello", "Goodbye", "Goodbye ends a conversation.", false), second));
    }
}
