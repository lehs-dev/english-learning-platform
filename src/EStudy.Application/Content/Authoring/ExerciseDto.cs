using System.Text.Json;

namespace EStudy.Application.Content;

public sealed record ExerciseDto(
    Guid Id,
    string Type,
    string EvaluatorVersion,
    JsonElement Answer,
    string? Feedback,
    bool Required,
    int MaxPoints,
    string? Hint = null
);
