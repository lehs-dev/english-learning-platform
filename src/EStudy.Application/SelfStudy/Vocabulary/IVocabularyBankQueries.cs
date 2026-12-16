namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyBankQueries
{
    Task<VocabularyOverview> VocabularyOverviewAsync(
        Guid learner,
        CancellationToken ct
    );
}
