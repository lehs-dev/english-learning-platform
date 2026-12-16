namespace EStudy.Application.Content.QuestionBank;

public sealed record SaveQuizRequest(
    Guid Revision,
    string? Title,
    Guid[]? QuestionIds,
    Guid[]? RefreshQuestionIds = null
);
