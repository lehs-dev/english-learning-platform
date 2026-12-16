using System.Text;
using System.Text.Json;
using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public static class ExerciseEvaluator
{
    public static ExerciseEvaluation Evaluate(
        string evaluatorVersion,
        string promptJson,
        string rubricJson,
        int maxPoints,
        string responseJson
    )
    {
        var type = TypeFor(evaluatorVersion);
        if (maxPoints is < 1 or > 100)
            throw InvalidRubric();
        var (prompt, rubric, quiz) = ReadRubric(type, promptJson, rubricJson);
        if (string.IsNullOrWhiteSpace(responseJson))
            throw InvalidAnswer();
        try
        {
            using var response = JsonDocument.Parse(responseJson);
            if (quiz is not null)
            {
                if (quiz.Prompt.Questions.Length != maxPoints)
                    throw InvalidRubric();
                var correctCount = quiz.Review(
                        ReadArray(
                            ResponseProperty(
                                response.RootElement,
                                "selectedOptionIds"
                            )
                        )
                    )
                    .Count(answer => answer.Correct);
                return new(
                    evaluatorVersion,
                    correctCount == maxPoints,
                    correctCount
                );
            }
            var correct = type switch
            {
                ExerciseType.Mcq => GradeMcq(
                    prompt,
                    rubric,
                    response.RootElement
                ),
                ExerciseType.FillBlank => GradeFillBlank(
                    rubric,
                    response.RootElement
                ),
                ExerciseType.Typing => GradeTyping(
                    evaluatorVersion,
                    rubric,
                    response.RootElement
                ),
                _ => throw InvalidRubric(),
            };
            return new(evaluatorVersion, correct, correct ? maxPoints : 0);
        }
        catch (JsonException)
        {
            throw InvalidAnswer();
        }
        catch (ArgumentException)
        {
            throw InvalidAnswer();
        }
        catch (InvalidOperationException)
        {
            throw InvalidAnswer();
        }
    }

    // The caller authorizes disclosure for this exercise. Return only the display answers.
    public static IReadOnlyList<string> RevealAnswer(
        string evaluatorVersion,
        string promptJson,
        string rubricJson
    )
    {
        var type = TypeFor(evaluatorVersion);
        var (prompt, rubric, quiz) = ReadRubric(type, promptJson, rubricJson);
        if (quiz is not null)
            return quiz.ReferenceAnswers();
        return type switch
        {
            ExerciseType.Mcq => CorrectOptionTexts(prompt, rubric),
            ExerciseType.FillBlank => rubric
                .GetProperty("acceptedAnswers")
                .EnumerateArray()
                .Select(blank => blank[0].GetString()!)
                .ToArray(),
            ExerciseType.Typing =>
            [
                rubric.GetProperty("expected").GetString()!,
            ],
            _ => throw InvalidRubric(),
        };
    }

    private static ExerciseType TypeFor(string evaluatorVersion) =>
        ExerciseSchema.TypeForVersion(evaluatorVersion)
        ?? throw new DomainException(
            "learning.unsupported_evaluator",
            "Unsupported evaluator version."
        );

    private static (
        JsonElement Prompt,
        JsonElement Rubric,
        QuizExercise? Quiz
    ) ReadRubric(ExerciseType type, string promptJson, string rubricJson)
    {
        if (
            string.IsNullOrWhiteSpace(promptJson)
            || string.IsNullOrWhiteSpace(rubricJson)
        )
            throw InvalidRubric();
        try
        {
            if (type == ExerciseType.Quiz)
                return (
                    default,
                    default,
                    QuizExercise.Read(promptJson, rubricJson)
                );
            var prompt = JsonElement.Parse(promptJson);
            var rubric = JsonElement.Parse(rubricJson);
            ExerciseSchema.ValidateFields(type, prompt, rubric);
            return (prompt, rubric, null);
        }
        catch (JsonException)
        {
            throw InvalidRubric();
        }
        catch (InvalidOperationException)
        {
            throw InvalidRubric();
        }
        catch (DomainException)
        {
            throw InvalidRubric();
        }
    }

    public static IReadOnlyList<QuizAnswerFeedback> ReviewQuiz(
        string promptJson,
        string rubricJson,
        string responseJson
    )
    {
        var quiz = QuizExercise.Read(promptJson, rubricJson);
        using var response = JsonDocument.Parse(responseJson);
        return quiz.Review(
            ReadArray(
                ResponseProperty(response.RootElement, "selectedOptionIds")
            )
        );
    }

    private static string[] CorrectOptionTexts(
        JsonElement prompt,
        JsonElement rubric
    )
    {
        var correctIds = rubric
            .GetProperty("correctOptionIds")
            .EnumerateArray()
            .Select(option => option.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        return prompt
            .GetProperty("options")
            .EnumerateArray()
            .Where(option =>
                correctIds.Contains(option.GetProperty("id").GetString()!)
            )
            .Select(option => option.GetProperty("text").GetString()!)
            .ToArray();
    }

    private static bool GradeMcq(
        JsonElement prompt,
        JsonElement rubric,
        JsonElement response
    )
    {
        var selected = ReadArray(
            ResponseProperty(response, "selectedOptionIds")
        );
        var options = prompt
            .GetProperty("options")
            .EnumerateArray()
            .Select(x => x.GetProperty("id").GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        var expected = rubric
            .GetProperty("correctOptionIds")
            .EnumerateArray()
            .Select(x => x.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        var submitted = selected.ToHashSet(StringComparer.Ordinal);
        if (
            submitted.Count != selected.Length
            || !submitted.IsSubsetOf(options)
        )
            throw InvalidAnswer();
        return submitted.SetEquals(expected);
    }

    private static bool GradeFillBlank(JsonElement rubric, JsonElement response)
    {
        var submitted = ReadArray(ResponseProperty(response, "answers"));
        var accepted = rubric
            .GetProperty("acceptedAnswers")
            .EnumerateArray()
            .ToArray();
        if (submitted.Length != accepted.Length)
            throw InvalidAnswer();
        // Validate every answer even when an earlier blank is incorrect.
        var normalized = submitted.Select(Normalize).ToArray();
        var correct = true;
        for (var i = 0; i < accepted.Length; i++)
        {
            var alternatives = accepted[i]
                .EnumerateArray()
                .Select(x => NormalizeRubric(x.GetString()!))
                .ToArray();
            correct &= alternatives.Contains(
                normalized[i],
                StringComparer.Ordinal
            );
        }
        return correct;
    }

    private static bool GradeTyping(
        string version,
        JsonElement rubric,
        JsonElement response
    )
    {
        var submitted = ReadText(ResponseProperty(response, "text"));
        var expected = rubric.GetProperty("expected").GetString()!;
        return version == ExerciseSchema.NormalizedTypingVersion
            ? NormalizeTypingAnswer(submitted)
                == NormalizeTypingAnswer(expected)
            : Normalize(submitted) == NormalizeRubric(expected);
    }

    public static string NormalizeTypingComparison(
        string version,
        string value
    ) =>
        version == ExerciseSchema.NormalizedTypingVersion
            ? NormalizeTypingAnswer(value)
            : NormalizeRubric(value);

    public static string NormalizeTypingAnswer(string value) =>
        Normalize(value)
            .ToLowerInvariant()
            .Replace('’', '\'')
            .Replace('‘', '\'')
            .Replace('“', '"')
            .Replace('”', '"')
            .TrimEnd(' ', '.', '!', '?', ',', ';', ':');

    private static JsonElement ResponseProperty(
        JsonElement response,
        string name
    )
    {
        if (response.ValueKind != JsonValueKind.Object)
            throw InvalidAnswer();
        var properties = response.EnumerateObject().ToArray();
        if (properties.Length != 1 || !properties[0].NameEquals(name))
            throw InvalidAnswer();
        return properties[0].Value;
    }

    private static string[] ReadArray(JsonElement value)
    {
        if (
            value.ValueKind != JsonValueKind.Array
            || value.GetArrayLength() == 0
        )
            throw InvalidAnswer();
        return value.EnumerateArray().Select(ReadText).ToArray();
    }

    private static string ReadText(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
            throw InvalidAnswer();
        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
            throw InvalidAnswer();
        return text;
    }

    // P-13: NFC and Unicode whitespace collapsing. Version 1 has no authored
    // case/punctuation configuration, so both are significant, as are accents.
    // Do not use this normalization for stable option identifiers.
    private static string Normalize(string value) =>
        string.Join(
            " ",
            value
                .Normalize(NormalizationForm.FormC)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );

    private static string NormalizeRubric(string value)
    {
        try
        {
            return Normalize(value);
        }
        catch (ArgumentException)
        {
            throw InvalidRubric();
        }
    }

    private static DomainException InvalidAnswer() =>
        new(
            "learning.invalid_answer",
            "Answer does not match the exercise response schema."
        );

    private static DomainException InvalidRubric() =>
        new(
            "content.invalid_exercise",
            "Exercise rubric or prompt is invalid."
        );
}
