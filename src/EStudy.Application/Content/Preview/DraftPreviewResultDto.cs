using System.Text.Json.Serialization;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record DraftPreviewResultDto(
    Guid ExerciseId,
    bool Correct,
    int EarnedPoints,
    int MaxPoints,
    string? Feedback,
    bool Simulated = true,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [property: JsonPropertyName("quizReview")]
        IReadOnlyList<QuizAnswerFeedback>? QuizAnswerFeedback = null
);
