namespace EStudy.Application.Content.QuestionBank;

public interface IQuestionBankPersistence
{
    Task<QuestionBankEntry?> FindOwnedAsync(
        Guid teacherId,
        Guid questionId,
        CancellationToken ct
    );
    Task<bool> TrySaveAsync(
        QuestionBankEntry entry,
        Guid? expectedRevision,
        CancellationToken ct
    );
}
