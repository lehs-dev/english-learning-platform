namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyBankCommands
{
    Task SaveBankAsync(
        Guid learner,
        SaveVocabularyBankRequest input,
        CancellationToken ct
    );
}
