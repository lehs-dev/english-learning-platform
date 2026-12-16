using EStudy.Application.Identity;

namespace EStudy.Application.Content.QuestionBank;

public interface IQuestionBankQueries
{
    Task<QuestionBankPageResponse> ListAsync(
        Actor actor,
        string? q,
        string? level,
        string? skill,
        string? topic,
        bool archived,
        int page,
        CancellationToken ct
    );
    Task<SelectedQuizQuestionsResponse> SelectAsync(
        Actor actor,
        SelectQuizQuestionsRequest input,
        CancellationToken ct
    );
}
