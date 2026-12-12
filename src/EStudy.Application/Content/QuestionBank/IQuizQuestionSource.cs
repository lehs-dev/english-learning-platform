namespace EStudy.Application.Content.QuestionBank;

public interface IQuizQuestionSource
{
    Task<IReadOnlyDictionary<Guid, QuestionBankEntry>> FindActiveOwnedAsync(
        Guid teacherId,
        Guid[] questionIds,
        CancellationToken ct
    );
}
