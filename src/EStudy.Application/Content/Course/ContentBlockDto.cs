using System.Text.Json;

namespace EStudy.Application.Content;

public sealed record ContentBlockDto(
    Guid Id,
    string Type,
    int Position,
    string SchemaVersion,
    JsonElement Payload,
    ExerciseDto? Exercise,
    bool RequiresAcknowledgment = false
);
