using System.Text.Json;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

// One allowlist for authored draft blocks and pinned Learner activities.
// Inputs are server-owned. The answer is validated but never serialized.
public static class ActivityResponseMapper
{
    public static ActivityViewDto Encode(ContentBlock block) =>
        Encode(
            block.Id,
            block.Position,
            block.Type,
            block.SchemaVersion,
            block.Payload,
            block.Exercise?.Id,
            block.Exercise?.EvaluatorVersion,
            block.Exercise?.AnswerJson,
            block.Exercise?.MaxPoints ?? 0,
            block.Exercise?.Required ?? block.RequiresAcknowledgment
        ) with
        {
            Media = block.Video is { } video
                ? new(
                    video.VideoAssetId,
                    video.CaptionsAssetId,
                    block.IsAudio ? "audio" : "video",
                    video.TranscriptAssetId
                )
                : null,
        };

    // UC-06/07 snapshot adapter passes immutable SessionActivity fields
    // here, never reading the current authored block or sending raw payload.
    public static ActivityViewDto Encode(
        Guid id,
        int position,
        BlockType blockType,
        string schemaVersion,
        string payloadJson,
        Guid? exerciseId,
        string? evaluatorVersion,
        string? answerJson,
        int maxPoints,
        bool required
    )
    {
        ActivityViewDto Unsupported() =>
            new(
                id,
                position,
                "unsupported",
                schemaVersion,
                Error: "Block không hợp lệ hoặc chưa được hỗ trợ."
            );

        if (string.IsNullOrWhiteSpace(payloadJson))
            return Unsupported();
        try
        {
            if (blockType == BlockType.Instruction)
            {
                var instructionBody = JsonElement.Parse(payloadJson);
                if (
                    schemaVersion == "instruction/1"
                    && exerciseId is null
                    && instructionBody.ValueKind == JsonValueKind.Object
                    && instructionBody.TryGetProperty(
                        "text",
                        out var instruction
                    )
                    && instruction.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(instruction.GetString())
                )
                    return new(
                        id,
                        position,
                        "instruction",
                        schemaVersion,
                        Text: instruction.GetString(),
                        Required: required
                    );

                return Unsupported();
            }
            if (
                blockType != BlockType.Exercise
                || exerciseId is null
                || exerciseId == Guid.Empty
                || evaluatorVersion != schemaVersion
                || answerJson is null
                || maxPoints is < 1 or > 100
            )
                return Unsupported();

            var type = ExerciseSchema.TypeForVersion(schemaVersion);
            if (type is null)
                return Unsupported();
            if (type == ExerciseType.Quiz)
            {
                var quiz = QuizExercise.Read(payloadJson, answerJson);
                if (quiz.Prompt.Questions.Length != maxPoints)
                    return Unsupported();
                return new(
                    id,
                    position,
                    "quiz",
                    schemaVersion,
                    exerciseId,
                    evaluatorVersion,
                    quiz.Prompt.Prompt,
                    MaxPoints: maxPoints,
                    Required: required,
                    Questions: quiz.Prompt.Questions.Select(
                            question => new QuizQuestionView(
                                question.Id,
                                question.Prompt,
                                question.Options,
                                question.Passage,
                                question.AudioAssetId.HasValue ? true : null
                            )
                        )
                        .ToArray()
                );
            }
            var payload = JsonElement.Parse(payloadJson);
            ExerciseSchema.ValidateFields(
                type.Value,
                payload,
                JsonElement.Parse(answerJson)
            );
            var prompt = payload.GetProperty("prompt").GetString()!;
            IReadOnlyList<ActivityOptionDto>? options =
                type == ExerciseType.Mcq
                    ? payload
                        .GetProperty("options")
                        .EnumerateArray()
                        .Select(option => new ActivityOptionDto(
                            option.GetProperty("id").GetString()!,
                            option.GetProperty("text").GetString()!
                        ))
                        .ToArray()
                    : null;
            int? blankCount =
                type == ExerciseType.FillBlank
                    ? prompt.Split("___", StringSplitOptions.None).Length - 1
                    : null;
            return new(
                id,
                position,
                schemaVersion.Split('/')[0],
                schemaVersion,
                exerciseId,
                evaluatorVersion,
                prompt,
                options,
                blankCount,
                maxPoints,
                required
            );
        }
        // UC-20's original validator can throw InvalidOperationException
        // on malformed rubric JSON. Never send raw exception details.
        catch (Exception ex)
            when (ex
                    is JsonException
                        or DomainException
                        or InvalidOperationException
                        or KeyNotFoundException
            )
        {
            return Unsupported();
        }
    }
}
