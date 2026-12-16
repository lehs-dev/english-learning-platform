namespace EStudy.Application.Content.QuestionBank;

public sealed record SelectQuizQuestionsRequest(
    int Count,
    string? MinLevel,
    string? MaxLevel,
    Guid[]? ExcludeIds = null
);
