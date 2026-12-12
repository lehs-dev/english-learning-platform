using System.Text.Json;
using EStudy.Domain.Common;
using EStudy.Domain.Media;

namespace EStudy.Domain.Content;

// A lesson is an ordered list of blocks. Instruction blocks carry text and
// are never scored; exercise blocks carry the prompt and own one Exercise
// with the answer rubric. The prompt (what the learner sees) and the answer
// (what the evaluator needs) are stored separately so the learning API can
// project the prompt without ever exposing correct answers.
public sealed class ContentBlock
{
    private ContentBlock() { }

    private ContentBlock(
        Guid id,
        Guid lessonId,
        BlockType type,
        int position,
        string payload,
        string schemaVersion,
        bool requiresAcknowledgment = false
    )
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

    internal static ContentBlock CreateInstruction(
        Guid id,
        Guid lessonId,
        int position,
        string text,
        bool requiresAcknowledgment
    ) =>
        new(
            id,
            lessonId,
            BlockType.Instruction,
            position,
            InstructionPayload(text),
            "instruction/1",
            requiresAcknowledgment
        );

    internal static ContentBlock CreateExercise(
        Guid lessonId,
        int position,
        string prompt,
        Exercise exercise
    ) =>
        new(
            exercise.BlockId,
            lessonId,
            BlockType.Exercise,
            position,
            prompt,
            exercise.EvaluatorVersion
        )
        {
            Exercise = exercise,
        };

    internal ContentBlock CopyForDraft(
        Guid lessonId,
        IReadOnlyDictionary<Guid, Guid> ids
    )
    {
        var copy = new ContentBlock(
            ids[Id],
            lessonId,
            Type,
            Position,
            Payload,
            SchemaVersion,
            RequiresAcknowledgment
        );
        if (Exercise is { } exercise)
            copy.Exercise = exercise.CopyForDraft(ids[exercise.Id], copy.Id);
        if (Video is { } video)
            copy.AttachVideo(video.CopyForBlock(copy.Id), IsAudio);
        return copy;
    }

    internal void SetPosition(int position) => Position = position;

    internal void EditInstruction(string text, bool requiresAcknowledgment)
    {
        Payload = Video is null
            ? InstructionPayload(text)
            : MediaInstructionPayload(text, IsAudio, Video);
        RequiresAcknowledgment = requiresAcknowledgment;
    }

    internal void AttachVideo(
        VideoAttachment video,
        bool audio = false,
        bool replace = false
    )
    {
        if (
            Type != BlockType.Instruction
            || Exercise is not null
            || Video is not null && !replace
            || video.BlockId != Id
        )
            throw new DomainException(
                "media.invalid_attachment",
                "An instruction block may have one media attachment."
            );
        if (Video is null)
            Video = video;
        else
            Video.ReplaceWith(video);
        Payload = MediaInstructionPayload(
            InstructionText(Payload),
            audio,
            video
        );
    }

    internal VideoAttachment DetachMedia()
    {
        var attachment = Video
            ?? throw new DomainException(
                "content.not_found",
                "Media attachment not found."
            );
        Video = null;
        Payload = InstructionPayload(InstructionText(Payload));
        return attachment;
    }

    private static string MediaInstructionPayload(
        string text,
        bool audio,
        VideoAttachment attachment
    ) =>
        JsonSerializer.Serialize(
            new
            {
                text,
                hasVideo = true,
                mediaKind = audio ? "audio" : "video",
                hasCaptions = attachment.CaptionsAssetId.HasValue,
                hasTranscript = attachment.TranscriptAssetId.HasValue,
            }
        );

    public static bool IsAudioPayload(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(
                    "mediaKind",
                    out var kind
                )
                && kind.ValueKind == JsonValueKind.String
                && kind.GetString() == "audio";
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool HasVideoPayload(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("hasVideo", out var flag)
                && flag.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    internal void EditTyping(string prompt, string expected)
    {
        if (ExerciseSchema.TypeForVersion(SchemaVersion) != ExerciseType.Typing)
            throw new DomainException(
                "content.invalid_exercise",
                "This editor supports typing exercises."
            );
        var payload = JsonSerializer.Serialize(new { prompt });
        var answer = JsonSerializer.Serialize(new { expected });
        ExerciseSchema.Validate(ExerciseType.Typing, payload, answer);
        Payload = payload;
        Exercise!.ChangeTypingAnswer(answer);
        SchemaVersion = Exercise.EvaluatorVersion;
    }

    internal QuizExercise ReadQuiz()
    {
        RequireQuiz();
        return QuizExercise.Read(Payload, Exercise!.AnswerJson);
    }

    internal void EditQuiz(string prompt, string rubric)
    {
        RequireQuiz();
        var quiz = QuizExercise.Read(prompt, rubric);
        Payload = prompt;
        Exercise!.ChangeQuizRubric(rubric, quiz.Prompt.Questions.Length);
    }

    private void RequireQuiz()
    {
        if (SchemaVersion != QuizExercise.Version)
            throw new DomainException(
                "content.not_found",
                "Không tìm thấy Quiz trong bài học."
            );
    }

    internal void ValidateForReview()
    {
        if (Type == BlockType.Instruction)
        {
            if (
                SchemaVersion != "instruction/1"
                || Exercise is not null
                || HasVideoPayload(Payload) != (Video is not null)
            )
                throw new DomainException(
                    "content.invalid_review_content",
                    "Instruction block schema is invalid."
                );
            try
            {
                using var doc = JsonDocument.Parse(Payload);
                if (
                    doc.RootElement.ValueKind != JsonValueKind.Object
                    || !doc.RootElement.TryGetProperty("text", out var text)
                    || text.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(text.GetString())
                    || text.GetString()!.Trim().Length > 4000
                )
                    throw new DomainException(
                        "content.invalid_review_content",
                        "Instruction text is required."
                    );
            }
            catch (JsonException)
            {
                throw new DomainException(
                    "content.invalid_review_content",
                    "Instruction payload must be valid JSON."
                );
            }
            return;
        }

        if (
            Type != BlockType.Exercise
            || Exercise is not { } exercise
            || exercise.BlockId != Id
            || exercise.EvaluatorVersion != SchemaVersion
            || exercise.MaxPoints is < 1 or > 100
        )
            throw new DomainException(
                "content.invalid_review_content",
                "Exercise or evaluator version is invalid."
            );

        var type = ExerciseSchema.TypeForVersion(SchemaVersion)
            ?? throw new DomainException(
                "content.invalid_review_content",
                "Unsupported evaluator version."
            );
        try
        {
            ExerciseSchema.Validate(
                type,
                Payload,
                exercise.AnswerJson,
                exercise.MaxPoints
            );
        }
        catch (DomainException ex)
        {
            throw new DomainException(
                "content.invalid_review_content",
                ex.Message
            );
        }
    }

    private static string InstructionPayload(string text) =>
        JsonSerializer.Serialize(new { text });

    internal static string InstructionText(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            return
                doc.RootElement.TryGetProperty("text", out var text)
                && text.ValueKind == JsonValueKind.String
                ? text.GetString() ?? ""
                : "";
        }
        catch (JsonException)
        {
            return "";
        }
    }
}
