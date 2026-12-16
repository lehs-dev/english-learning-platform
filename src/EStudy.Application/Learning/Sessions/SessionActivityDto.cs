using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionActivityDto(
    Guid? BlockId,
    Guid? ExerciseId,
    int Position,
    string Type,
    string SchemaVersion,
    string? EvaluatorVersion,
    JsonElement Payload,
    bool Required,
    int MaxPoints,
    DateTimeOffset? AcknowledgedAt = null,
    bool CanRequestHint = false,
    bool CanReveal = false,
    IReadOnlyList<string>? Hint = null,
    IReadOnlyList<string>? RevealedAnswer = null
)
{
    public static SessionActivityDto FromActivity(
        SessionActivity activity,
        Session? session = null
    )
    {
        var required = activity.Required || activity.RequiresAcknowledgment;
        var view = ActivityResponseMapper.Encode(
            activity.BlockId,
            activity.Position,
            activity.Type,
            activity.SchemaVersion,
            activity.Payload,
            activity.ExerciseId,
            activity.EvaluatorVersion,
            activity.AnswerJson,
            activity.MaxPoints,
            required
        );
        // Adapt the shared allowlist to the existing session wire shape.
        var payload = view.Type switch
        {
            "instruction" => ContentBlock.HasVideoPayload(activity.Payload)
                ? JsonSerializer.SerializeToElement(
                    new { text = view.Text, hasVideo = true }
                )
                : JsonSerializer.SerializeToElement(new { text = view.Text }),
            "mcq" => JsonSerializer.SerializeToElement(
                new
                {
                    prompt = view.Text,
                    options = view.Options!.Select(o => new
                    {
                        id = o.Id,
                        text = o.Text,
                    }),
                }
            ),
            "typing" or "fill-blank" => JsonSerializer.SerializeToElement(
                new { prompt = view.Text }
            ),
            "quiz" => JsonSerializer.SerializeToElement(
                new { prompt = view.Text, questions = view.Questions },
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
            ),
            _ => JsonSerializer.SerializeToElement(new { }),
        };
        var dto = new SessionActivityDto(
            activity.BlockId,
            activity.ExerciseId,
            activity.Position,
            activity.Type.ToString(),
            activity.SchemaVersion,
            activity.EvaluatorVersion,
            payload,
            required,
            activity.MaxPoints,
            activity.AcknowledgedAt
        );
        if (
            session is null
            || session.Mode == SessionMode.Test
            || view.Type == "quiz"
            || view.ExerciseId is not Guid exerciseId
        )
            return dto;

        var usedHint = session.HasUsedAssistance(
            exerciseId,
            AssistanceKind.Hint
        );
        var revealed = session.HasUsedAssistance(
            exerciseId,
            AssistanceKind.Reveal
        );
        var active = session.Status == SessionStatus.Active;
        return dto with
        {
            CanRequestHint = active && activity.Hint is not null && !usedHint,
            CanReveal =
                active && !revealed && !session.HasCreditedAnswer(exerciseId),
            Hint = usedHint
                ? SessionAssistanceDto.GetContent(activity, AssistanceKind.Hint)
                : null,
            RevealedAnswer = revealed
                ? SessionAssistanceDto.GetContent(
                    activity,
                    AssistanceKind.Reveal
                )
                : null,
        };
    }

    public static SessionActivityDto Legacy(string instruction) =>
        new(
            null,
            null,
            1,
            nameof(BlockType.Instruction),
            "instruction/1",
            null,
            JsonSerializer.SerializeToElement(new { text = instruction }),
            false,
            0
        );
}
