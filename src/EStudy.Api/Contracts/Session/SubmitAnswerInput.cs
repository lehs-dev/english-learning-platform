using System.Text.Json;

internal sealed record SubmitAnswerInput(
    Guid ExerciseId,
    Guid Revision,
    string RequestKey,
    JsonElement Answer
);
