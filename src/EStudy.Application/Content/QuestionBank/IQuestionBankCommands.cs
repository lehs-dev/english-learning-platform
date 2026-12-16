using EStudy.Application.Identity;

namespace EStudy.Application.Content.QuestionBank;

public interface IQuestionBankCommands
{
    Task<QuestionBankQuestionResponse> SaveAsync(
        Actor actor,
        Guid? id,
        SaveQuestionRequest input,
        CancellationToken ct
    );
    Task<QuestionBankQuestionResponse> CloneAsync(
        Actor actor,
        Guid id,
        ChangeQuestionStateRequest command,
        CancellationToken ct
    );
    Task ArchiveAsync(
        Actor actor,
        Guid id,
        ChangeQuestionStateRequest command,
        CancellationToken ct
    );
}
