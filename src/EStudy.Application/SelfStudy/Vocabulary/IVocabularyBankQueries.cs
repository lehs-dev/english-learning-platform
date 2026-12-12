namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyBankQueries
{
    Task<object> VocabularyOverviewAsync(Guid learner, CancellationToken ct);
}
