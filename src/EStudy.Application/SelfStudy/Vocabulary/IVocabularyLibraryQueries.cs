using EStudy.Application.SelfStudy.Catalog;

namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyLibraryQueries
{
    Task<IReadOnlyList<VocabularyWord>> DictionaryAsync(
        string? query,
        string? language,
        CancellationToken ct
    );
    Task<VocabularyLibraryPageResponse> PageAsync(
        string? bank,
        string? level,
        string? topic,
        string? query,
        string? language,
        int page,
        CancellationToken ct
    );
}
