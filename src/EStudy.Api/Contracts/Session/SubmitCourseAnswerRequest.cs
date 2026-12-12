using System.Text.Json;

internal sealed record SubmitCourseAnswerRequest(
    Guid ExerciseId,
    Guid Revision,
    string RequestKey,
    JsonElement Answer
);
