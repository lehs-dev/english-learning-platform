using System.Text.Json;

internal sealed record AddCourseExerciseRequest(
    Guid Revision,
    string Type,
    JsonElement Prompt,
    JsonElement Answer,
    string? Feedback = null,
    int? MaxPoints = null,
    bool? Required = null,
    string? Hint = null
);
