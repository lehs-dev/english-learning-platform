using System.Text.Json;
using EStudy.Domain.Common;
using EStudy.Domain.Media;

namespace EStudy.Domain.Content;

public enum BlockType { Instruction, Exercise }

public enum ExerciseType { Mcq, FillBlank, Typing, Quiz }

// A lesson is an ordered list of blocks. Instruction blocks carry text and
// are never scored; exercise blocks carry the prompt and own one Exercise
// with the answer rubric. The prompt (what the learner sees) and the answer
// (what the evaluator needs) are stored separately so the learning API can
// project the prompt without ever exposing correct answers.
public sealed class ContentBlock
{
    private ContentBlock() { }
    internal ContentBlock(Guid id, Guid lessonId, BlockType type, int position, string payload, string schemaVersion,
        bool requiresAcknowledgment = false)
    {
        Id = id;
        LessonId = lessonId;
        Type = type;
        Position = position;
        Payload = payload;
        SchemaVersion = schemaVersion;
        RequiresAcknowledgment = requiresAcknowledgment;
    }
    public Guid Id { get; private set; }
    public Guid LessonId { get; private set; }
    public BlockType Type { get; private set; }
    public int Position { get; private set; }
    public string Payload { get; private set; } = null!;
    public string SchemaVersion { get; private set; } = null!;
    public bool RequiresAcknowledgment { get; private set; }
    public Exercise? Exercise { get; private set; }
    public VideoAttachment? Video { get; private set; }
    public bool IsAudio => IsAudioPayload(Payload);
    internal void SetPosition(int position) => Position = position;
    internal void UpdatePayload(string payload) =>
        Payload = Video is null ? payload : MediaInstructionPayload(InstructionText(payload), IsAudio, Video);

    internal void EditInstruction(string text, bool requiresAcknowledgment)
    {
        UpdatePayload(InstructionPayload(text));
        RequiresAcknowledgment = requiresAcknowledgment;
    }

    internal void AttachVideo(VideoAttachment video, bool audio = false, bool replace = false)
    {
        if (Type != BlockType.Instruction || Exercise is not null || Video is not null && !replace ||
            video.BlockId != Id)
            throw new DomainException("media.invalid_attachment", "An instruction block may have one media attachment.");
        if (Video is null)
            Video = video;
        else
            Video.ReplaceWith(video);
        Payload = MediaInstructionPayload(InstructionText(Payload), audio, video);
    }

    internal VideoAttachment DetachMedia()
    {
        var attachment = Video ?? throw new DomainException("content.not_found", "Media attachment not found.");
        Video = null;
        Payload = InstructionPayload(InstructionText(Payload));
        return attachment;
    }

    private static string MediaInstructionPayload(string text, bool audio, VideoAttachment attachment) =>
        JsonSerializer.Serialize(new
        {
            text,
            hasVideo = true,
            mediaKind = audio ? "audio" : "video",
            hasCaptions = attachment.CaptionsAssetId.HasValue,
            hasTranscript = attachment.TranscriptAssetId.HasValue
        });

    public static bool IsAudioPayload(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("mediaKind", out var kind) && kind.ValueKind == JsonValueKind.String &&
                kind.GetString() == "audio";
        }
        catch (JsonException) { return false; }
    }

    public static bool HasVideoPayload(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            return doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("hasVideo", out var flag) && flag.ValueKind == JsonValueKind.True;
        }
        catch (JsonException) { return false; }
    }
    internal void AttachExercise(Exercise exercise) => Exercise = exercise;

    internal void EditTyping(string payload, string answer)
    {
        Payload = payload;
        SchemaVersion = "typing/2";
        Exercise!.ChangeTypingAnswer(answer);
    }

    internal void EditQuiz(string payload, string rubric, int questionCount)
    {
        Payload = payload;
        Exercise!.ChangeQuizRubric(rubric, questionCount);
    }

    internal void ValidateForReview()
    {
        if (Type == BlockType.Instruction)
        {
            if (SchemaVersion != "instruction/1" || Exercise is not null || HasVideoPayload(Payload) != (Video is not null))
                throw new DomainException("content.invalid_review_content", "Instruction block schema is invalid.");
            try
            {
                using var doc = JsonDocument.Parse(Payload);
                if (doc.RootElement.ValueKind != JsonValueKind.Object
                    || !doc.RootElement.TryGetProperty("text", out var text)
                    || text.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(text.GetString())
                    || text.GetString()!.Trim().Length > 4000)
                    throw new DomainException("content.invalid_review_content", "Instruction text is required.");
            }
            catch (JsonException)
            {
                throw new DomainException("content.invalid_review_content", "Instruction payload must be valid JSON.");
            }
            return;
        }

        if (Type != BlockType.Exercise || Exercise is not { } exercise
            || exercise.BlockId != Id || exercise.EvaluatorVersion != SchemaVersion
            || exercise.MaxPoints is < 1 or > 100)
            throw new DomainException("content.invalid_review_content", "Exercise or evaluator version is invalid.");

        var type = SchemaVersion switch
        {
            "mcq/1" => ExerciseType.Mcq,
            "fill-blank/1" => ExerciseType.FillBlank,
            "typing/1" or "typing/2" => ExerciseType.Typing,
            QuizExercise.Version => ExerciseType.Quiz,
            _ => throw new DomainException("content.invalid_review_content", "Unsupported evaluator version.")
        };
        try
        {
            ExerciseSchema.Validate(type, Payload, exercise.AnswerJson);
            if (type == ExerciseType.Quiz && QuizExercise.Read(Payload, exercise.AnswerJson).Prompt.Questions.Length != exercise.MaxPoints)
                throw new DomainException("content.invalid_exercise", "Mỗi câu Quiz có đúng một điểm.");
        }
        catch (DomainException ex)
        {
            throw new DomainException("content.invalid_review_content", ex.Message);
        }
    }

    internal static string InstructionPayload(string text) =>
        JsonSerializer.Serialize(new { text });

    internal static string InstructionText(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            return doc.RootElement.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String
                ? text.GetString() ?? ""
                : "";
        }
        catch (JsonException) { return ""; }
    }
}

public sealed class Exercise
{
    private Exercise() { }
    internal Exercise(Guid id, Guid blockId, string evaluatorVersion, string answerJson, string? feedback, bool required, int maxPoints, string? hint = null)
    {
        Id = id;
        BlockId = blockId;
        EvaluatorVersion = evaluatorVersion;
        AnswerJson = answerJson;
        Feedback = feedback;
        Required = required;
        MaxPoints = maxPoints;
        Hint = hint;
    }
    public Guid Id { get; private set; }
    public Guid BlockId { get; private set; }
    public string EvaluatorVersion { get; private set; } = null!;
    public string AnswerJson { get; private set; } = null!;
    public string? Feedback { get; private set; }
    public string? Hint { get; private set; }
    public bool Required { get; private set; }
    internal void ChangeTypingAnswer(string answerJson)
    {
        EvaluatorVersion = "typing/2";
        AnswerJson = answerJson;
    }
    internal void ChangeQuizRubric(string answerJson, int questionCount)
    {
        AnswerJson = answerJson;
        MaxPoints = questionCount;
    }
    public int MaxPoints { get; private set; }
}

// Per-type authoring schema validation (BR-011). The prompt and the answer
// are validated together: an exercise is only valid when its answer matches
// its prompt (correct options exist, blank counts match, expected text is
// present). Invalid content throws before anything is added to the
// aggregate, so a rejected call leaves no block behind.
public static class ExerciseSchema
{
    public static string SchemaVersion(ExerciseType type) => type switch
    {
        ExerciseType.Mcq => "mcq/1",
        ExerciseType.FillBlank => "fill-blank/1",
        ExerciseType.Typing => "typing/1",
        ExerciseType.Quiz => QuizExercise.Version,
        _ => throw new DomainException("content.invalid_exercise", "Unknown exercise type.")
    };

    public static void Validate(ExerciseType type, string promptJson, string answerJson)
    {
        if (string.IsNullOrWhiteSpace(promptJson) || string.IsNullOrWhiteSpace(answerJson))
            throw Invalid("Exercise prompt and answer are required.");
        try
        {
            if (type == ExerciseType.Quiz)
            {
                _ = QuizExercise.Read(promptJson, answerJson);
                return;
            }
            using var prompt = JsonDocument.Parse(promptJson);
            using var answer = JsonDocument.Parse(answerJson);
            if (prompt.RootElement.ValueKind != JsonValueKind.Object || answer.RootElement.ValueKind != JsonValueKind.Object)
                throw Invalid("Exercise prompt and answer must be JSON objects.");
            switch (type)
            {
                case ExerciseType.Mcq:
                    ValidateMcq(prompt.RootElement, answer.RootElement);
                    break;
                case ExerciseType.FillBlank:
                    ValidateFillBlank(prompt.RootElement, answer.RootElement);
                    break;
                case ExerciseType.Typing:
                    ValidateTyping(prompt.RootElement, answer.RootElement);
                    break;
                default:
                    throw Invalid("Unknown exercise type.");
            }
        }
        catch (JsonException) { throw Invalid("Exercise content must be valid JSON."); }
    }

    private static void ValidateMcq(JsonElement prompt, JsonElement answer)
    {
        var text = RequiredString(prompt, "prompt");
        if (prompt.ValueKind != JsonValueKind.Object || string.IsNullOrWhiteSpace(text))
            throw Invalid("MCQ prompt is required.");
        if (!prompt.TryGetProperty("options", out var options) || options.ValueKind != JsonValueKind.Array || options.GetArrayLength() < 2)
            throw Invalid("MCQ needs at least two options.");
        var ids = new HashSet<string>();
        foreach (var option in options.EnumerateArray())
        {
            var id = RequiredString(option, "id");
            var optionText = RequiredString(option, "text");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(optionText) || !ids.Add(id))
                throw Invalid("MCQ options need unique ids and non-empty text.");
        }
        if (!answer.TryGetProperty("correctOptionIds", out var correct) || correct.ValueKind != JsonValueKind.Array || correct.GetArrayLength() < 1)
            throw Invalid("MCQ needs at least one correct option.");
        foreach (var id in correct.EnumerateArray())
        {
            if (id.ValueKind != JsonValueKind.String || !ids.Contains(id.GetString()!))
                throw Invalid("MCQ correct option must be one of the options.");
        }
    }

    private static void ValidateFillBlank(JsonElement prompt, JsonElement answer)
    {
        var text = RequiredString(prompt, "prompt");
        if (string.IsNullOrWhiteSpace(text))
            throw Invalid("Fill-blank prompt is required.");
        var blanks = CountBlanks(text!);
        if (blanks < 1)
            throw Invalid("Fill-blank prompt needs at least one blank (___).");
        if (!answer.TryGetProperty("acceptedAnswers", out var accepted) || accepted.ValueKind != JsonValueKind.Array || accepted.GetArrayLength() != blanks)
            throw Invalid("Fill-blank answers must cover every blank.");
        foreach (var perBlank in accepted.EnumerateArray())
        {
            if (perBlank.ValueKind != JsonValueKind.Array || perBlank.GetArrayLength() < 1)
                throw Invalid("Each blank needs at least one accepted answer.");
            foreach (var acceptedAnswer in perBlank.EnumerateArray())
            {
                if (acceptedAnswer.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(acceptedAnswer.GetString()))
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
        while ((index = text.IndexOf("___", index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += 3;
        }
        return count;
    }

    private static string? RequiredString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static DomainException Invalid(string message) =>
        new("content.invalid_exercise", message);
}
