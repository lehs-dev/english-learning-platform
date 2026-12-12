using System.Text.Json.Serialization;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record QuizQuestionView(
    string Id,
    string Prompt,
    QuizOption[] Options,
    string? Passage,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        bool? HasAudio = null
);
