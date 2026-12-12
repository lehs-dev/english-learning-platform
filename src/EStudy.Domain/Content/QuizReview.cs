namespace EStudy.Domain.Content;

public sealed record QuizReview(
    string Prompt,
    string Submitted,
    string Reference,
    string? Explanation,
    bool Correct
);
