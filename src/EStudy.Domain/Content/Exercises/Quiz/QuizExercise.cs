using System.Text.Json;
using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public sealed class QuizExercise
{
    public const string Version = "quiz/1";
    public const int MaxQuestions = 100;
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );
    public QuizPrompt Prompt { get; }
    private readonly Dictionary<string, QuizKey> answers;

    private QuizExercise(QuizPrompt prompt, Dictionary<string, QuizKey> answers)
    {
        Prompt = prompt;
        this.answers = answers;
    }

    public QuizKey AnswerFor(QuizQuestion question) => answers[question.Id];

    public static QuizExercise Read(string promptJson, string rubricJson)
    {
        var prompt = JsonSerializer.Deserialize<QuizPrompt>(promptJson, Json);
        var rubric = JsonSerializer.Deserialize<QuizRubric>(rubricJson, Json);
        if (
            prompt is null
            || !Required(prompt.Prompt, 160)
            || prompt.Questions is not { Length: >= 1 and <= MaxQuestions }
            || rubric?.Answers is null
            || rubric.Answers.Length != prompt.Questions.Length
        )
            throw Invalid();
        var questionIds = new HashSet<string>(StringComparer.Ordinal);
        var optionIds = new HashSet<string>(StringComparer.Ordinal);
        var answers = new Dictionary<string, QuizKey>(StringComparer.Ordinal);
        foreach (var answer in rubric.Answers)
        {
            if (
                answer is null
                || !Required(answer.QuestionId, 64)
                || !Required(answer.OptionId, 80)
                || answer.Explanation?.Length > 2000
                || !answers.TryAdd(answer.QuestionId, answer)
            )
                throw Invalid();
        }
        foreach (var question in prompt.Questions)
        {
            if (
                question is null
                || !Required(question.Id, 64)
                || !questionIds.Add(question.Id)
                || !Required(question.Prompt, 2000)
                || question.Passage?.Length > 4000
                || question.AudioAssetId == Guid.Empty
                || question.Options is not { Length: >= 2 and <= 8 }
                || !answers.TryGetValue(question.Id, out var answer)
            )
                throw Invalid();
            foreach (var option in question.Options)
                if (
                    option is null
                    || !Required(option.Id, 80)
                    || !optionIds.Add(option.Id)
                    || !Required(option.Text, 600)
                )
                    throw Invalid();
            if (!question.Options.Any(option => option.Id == answer.OptionId))
                throw Invalid();
        }
        return new(prompt, answers);
    }

    public IReadOnlyList<QuizAnswerFeedback> Review(
        IReadOnlyCollection<string> submitted
    )
    {
        var selected = submitted.ToHashSet(StringComparer.Ordinal);
        if (
            selected.Count != submitted.Count
            || selected.Count != Prompt.Questions.Length
        )
            throw InvalidAnswer();
        var result = new List<QuizAnswerFeedback>();
        foreach (var question in Prompt.Questions)
        {
            var choices = question
                .Options.Where(option => selected.Contains(option.Id))
                .ToArray();
            if (choices.Length != 1)
                throw InvalidAnswer();
            var answer = answers[question.Id];
            var reference = question.Options.Single(option =>
                option.Id == answer.OptionId
            );
            result.Add(
                new(
                    question.Prompt,
                    choices[0].Text,
                    reference.Text,
                    answer.Explanation,
                    choices[0].Id == reference.Id
                )
            );
        }
        return result;
    }

    public IReadOnlyList<string> ReferenceAnswers() =>
        Prompt
            .Questions.Select(question =>
                question
                    .Options.Single(option =>
                        option.Id == answers[question.Id].OptionId
                    )
                    .Text
            )
            .ToArray();

    private static bool Required(string? value, int length) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= length;

    private static DomainException Invalid() =>
        new(
            "content.invalid_exercise",
            "Quiz cần câu hỏi riêng, ít nhất hai lựa chọn và đúng một đáp án cho mỗi câu."
        );

    private static DomainException InvalidAnswer() =>
        new(
            "learning.invalid_answer",
            "Chọn đúng một đáp án cho mỗi câu Quiz."
        );
}
