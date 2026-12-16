using EStudy.Application.SelfStudy.Catalog;

namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed class VocabularyLibraryService(IVocabularyWordSource source)
    : IVocabularyLibraryQueries
{
    private const int PageSize = 20;

    public async Task<IReadOnlyList<VocabularyWord>> DictionaryAsync(
        string? query,
        string? language,
        CancellationToken ct
    ) =>
        StudyCatalogPolicy.Dictionary(
            await source.WordsAsync(ct),
            query,
            language
        );

    public async Task<VocabularyLibraryPageResponse> PageAsync(
        string? bank,
        string? level,
        string? topic,
        string? query,
        string? language,
        int page,
        CancellationToken ct
    )
    {
        var words = await source.WordsAsync(ct);
        var bankWords = VocabularyCatalogPolicy.InBank(words, bank).ToArray();
        var filtered = StudyCatalogPolicy.Dictionary(
            bankWords
                .Where(word =>
                    (
                        level is null
                        || VocabularyCatalogPolicy.HasLevel(word, level)
                    ) && (topic is null || word.Topic == topic)
                )
                .ToArray(),
            query,
            language
        );
        var pages = Math.Max(1, (filtered.Count + PageSize - 1) / PageSize);
        var currentPage = Math.Clamp(page, 1, pages);
        return new(
            words.Length,
            bankWords.Length,
            filtered.Count,
            currentPage,
            pages,
            filtered
                .Skip((currentPage - 1) * PageSize)
                .Take(PageSize)
                .ToArray(),
            filtered.Count == 0 && language != "vi" && bank is null
                ? VocabularyCatalogPolicy.Nearby(words, query)
                : []
        );
    }
}
