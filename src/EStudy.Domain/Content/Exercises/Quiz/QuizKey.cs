namespace EStudy.Domain.Content;

public sealed record QuizKey(
    string QuestionId,
    string OptionId,
    string? Explanation
);
