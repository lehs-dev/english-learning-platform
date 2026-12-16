namespace EStudy.Application.Content.QuestionBank;

public sealed record QuestionBankPageResponse(
    int Page,
    bool HasMore,
    IReadOnlyList<QuestionBankQuestionResponse> Items
);
