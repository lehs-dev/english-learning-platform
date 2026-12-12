using System.Text.Json.Serialization;

namespace EStudy.Application.Content;

public sealed record ActivityViewDto(
    Guid Id,
    int Position,
    string Type,
    string SchemaVersion,
    Guid? ExerciseId = null,
    string? EvaluatorVersion = null,
    string? Text = null,
    IReadOnlyList<ActivityOptionDto>? Options = null,
    int? BlankCount = null,
    int? MaxPoints = null,
    bool? Required = null,
    string? Error = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyList<QuizQuestionView>? Questions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        AuthorMediaPreview? Media = null
);
