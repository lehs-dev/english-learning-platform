namespace EStudy.Application.Content.QuestionBank;

public sealed record SelectedQuizQuestionsResponse(
    IReadOnlyList<QuestionBankQuestionResponse> Items
);
