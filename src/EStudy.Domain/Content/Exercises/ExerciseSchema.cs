using System.Text.Json;
using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// Prompt and answer are validated together, before the block is attached to its lesson.
public static class ExerciseSchema
{
    private const string MultipleChoiceVersion = "mcq/1";
    private const string FillBlankVersion = "fill-blank/1";
    private const string TypingVersion = "typing/1";
    internal const string NormalizedTypingVersion = "typing/2";

    public static ExerciseType? TypeForVersion(string version) =>
        version switch
        {
            MultipleChoiceVersion => ExerciseType.Mcq,
            FillBlankVersion => ExerciseType.FillBlank,
            TypingVersion or NormalizedTypingVersion => ExerciseType.Typing,
            QuizExercise.Version => ExerciseType.Quiz,
            _ => null,
        };

    public static string SchemaVersion(ExerciseType type) =>
        SchemaVersion(type, normalizeTypingAnswer: false);

    internal static string SchemaVersion(
        ExerciseType type,
        bool normalizeTypingAnswer
    ) =>
        type switch
        {
            ExerciseType.Mcq => MultipleChoiceVersion,
            ExerciseType.FillBlank => FillBlankVersion,
            ExerciseType.Typing => normalizeTypingAnswer
                ? NormalizedTypingVersion
                : TypingVersion,
            ExerciseType.Quiz => QuizExercise.Version,
            _ => throw new DomainException(
                "content.invalid_exercise",
                "Unknown exercise type."
            ),
        };

    public static void Validate(
        ExerciseType type,
        string promptJson,
        string answerJson
    ) => Validate(type, promptJson, answerJson, null);

    internal static void Validate(
        ExerciseType type,
        string promptJson,
        string answerJson,
        int? maxPoints
    )
    {
        if (
            string.IsNullOrWhiteSpace(promptJson)
            || string.IsNullOrWhiteSpace(answerJson)
        )
            throw Invalid("Exercise prompt and answer are required.");
        try
        {
            if (type == ExerciseType.Quiz)
            {
                var quiz = QuizExercise.Read(promptJson, answerJson);
                if (
                    maxPoints.HasValue
                    && quiz.Prompt.Questions.Length != maxPoints.Value
                )
                    throw Invalid("Mỗi câu Quiz có đúng một điểm.");
                return;
            }
            using var prompt = JsonDocument.Parse(promptJson);
            using var answer = JsonDocument.Parse(answerJson);
            ValidateFields(type, prompt.RootElement, answer.RootElement);
        }
        catch (JsonException)
        {
            throw Invalid("Exercise content must be valid JSON.");
        }
    }

    // QuizExercise validates its own typed questions and answer keys.
    public static void ValidateFields(
        ExerciseType type,
        JsonElement prompt,
        JsonElement answer
    )
    {
        if (
            prompt.ValueKind != JsonValueKind.Object
            || answer.ValueKind != JsonValueKind.Object
        )
            throw Invalid("Exercise prompt and answer must be JSON objects.");
        switch (type)
        {
            case ExerciseType.Mcq:
                ValidateMcq(prompt, answer);
                break;
            case ExerciseType.FillBlank:
                ValidateFillBlank(prompt, answer);
                break;
            case ExerciseType.Typing:
                ValidateTyping(prompt, answer);
                break;
            default:
                throw Invalid("Unknown exercise type.");
        }
    }

    private static void ValidateMcq(JsonElement prompt, JsonElement answer)
    {
        var text = RequiredString(prompt, "prompt");
        if (
            prompt.ValueKind != JsonValueKind.Object
            || string.IsNullOrWhiteSpace(text)
        )
            throw Invalid("MCQ prompt is required.");
        if (
            !prompt.TryGetProperty("options", out var options)
            || options.ValueKind != JsonValueKind.Array
            || options.GetArrayLength() < 2
        )
            throw Invalid("MCQ needs at least two options.");
        var ids = new HashSet<string>();
        foreach (var option in options.EnumerateArray())
        {
            var id = RequiredString(option, "id");
            var optionText = RequiredString(option, "text");
            if (
                string.IsNullOrWhiteSpace(id)
                || string.IsNullOrWhiteSpace(optionText)
                || !ids.Add(id)
            )
                throw Invalid(
                    "MCQ options need unique ids and non-empty text."
                );
        }
        if (
            !answer.TryGetProperty("correctOptionIds", out var correct)
            || correct.ValueKind != JsonValueKind.Array
            || correct.GetArrayLength() < 1
        )
            throw Invalid("MCQ needs at least one correct option.");
        foreach (var id in correct.EnumerateArray())
        {
            if (
                id.ValueKind != JsonValueKind.String
                || !ids.Contains(id.GetString()!)
            )
                throw Invalid("MCQ correct option must be one of the options.");
        }
    }

    private static void ValidateFillBlank(
        JsonElement prompt,
        JsonElement answer
    )
    {
        var text = RequiredString(prompt, "prompt");
        if (string.IsNullOrWhiteSpace(text))
            throw Invalid("Fill-blank prompt is required.");
        var blanks = CountBlanks(text!);
        if (blanks < 1)
            throw Invalid("Fill-blank prompt needs at least one blank (___).");
        if (
            !answer.TryGetProperty("acceptedAnswers", out var accepted)
            || accepted.ValueKind != JsonValueKind.Array
            || accepted.GetArrayLength() != blanks
        )
            throw Invalid("Fill-blank answers must cover every blank.");
        foreach (var perBlank in accepted.EnumerateArray())
        {
            if (
                perBlank.ValueKind != JsonValueKind.Array
                || perBlank.GetArrayLength() < 1
            )
                throw Invalid("Each blank needs at least one accepted answer.");
            foreach (var acceptedAnswer in perBlank.EnumerateArray())
            {
                if (
                    acceptedAnswer.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(acceptedAnswer.GetString())
                )
                    throw Invalid("Accepted answers must be non-empty text.");
            }
        }
    }

    private static void ValidateTyping(JsonElement prompt, JsonElement answer)
    {
        if (string.IsNullOrWhiteSpace(RequiredString(prompt, "prompt")))
            throw Invalid("Typing prompt is required.");
        if (string.IsNullOrWhiteSpace(RequiredString(answer, "expected")))
            throw Invalid("Typing expected answer is required.");
    }

    private static int CountBlanks(string text)
    {
        var count = 0;
        var index = 0;
        while (
            (index = text.IndexOf("___", index, StringComparison.Ordinal)) >= 0
        )
        {
            count++;
            index += 3;
        }
        return count;
    }

    private static string? RequiredString(
        JsonElement element,
        string property
    ) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static DomainException Invalid(string message) =>
        new("content.invalid_exercise", message);
}
