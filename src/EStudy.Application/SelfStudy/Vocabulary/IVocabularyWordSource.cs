using EStudy.Application.SelfStudy.Catalog;

namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyWordSource
{
    Task<VocabularyWord[]> WordsAsync(CancellationToken ct);
}
