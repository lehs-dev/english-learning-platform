using System.Text.Json.Serialization;
using EStudy.Domain.Content;

namespace EStudy.Application.Learning;

public sealed record CompletionExerciseResultDto(
    Guid ExerciseId,
    bool Correct,
    int EarnedPoints,
    int MaxPoints,
    string? Feedback,
    IReadOnlyList<string>? SubmittedAnswers = null,
    IReadOnlyList<string>? ReferenceAnswers = null,
    [property: JsonPropertyName("quizReview")]
        IReadOnlyList<QuizAnswerFeedback>? QuizAnswerFeedback = null,
    TypingComparisonDto? TypingComparison = null
);
