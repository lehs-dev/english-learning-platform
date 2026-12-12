namespace EStudy.Application.Retention;

public interface IVocabularyQueries
{
    Task<IReadOnlyList<VocabularyEntryDto>> EntriesAsync(
        string? languageCode,
        string? normalizedPrefix,
        int skip,
        int take,
        CancellationToken ct
    );
    Task<IReadOnlyList<BankItemDto>> BankAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken ct
    );
}
