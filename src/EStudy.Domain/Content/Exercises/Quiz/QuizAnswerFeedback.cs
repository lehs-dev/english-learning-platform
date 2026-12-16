namespace EStudy.Domain.Content;

public sealed record QuizAnswerFeedback(
    string Prompt,
    string Submitted,
    string Reference,
    string? Explanation,
    bool Correct
);
