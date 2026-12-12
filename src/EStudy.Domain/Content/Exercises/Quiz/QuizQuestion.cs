using System.Text.Json.Serialization;

namespace EStudy.Domain.Content;

public sealed record QuizQuestion(
    string Id,
    string Prompt,
    QuizOption[] Options,
    string? Passage = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        Guid? AudioAssetId = null
);
