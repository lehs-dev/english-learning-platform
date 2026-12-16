using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Vocabulary;

namespace EStudy.Core.Tests.SelfStudy;

internal sealed class InMemoryVocabularyWords(params VocabularyWord[] words)
    : IVocabularyWordSource
{
    public Task<VocabularyWord[]> WordsAsync(CancellationToken ct) =>
        Task.FromResult(words);
}
