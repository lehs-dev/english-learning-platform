using EStudy.Domain.Retention.Lexicon;

namespace EStudy.Application.Retention.Lexicon;

public interface IDictionaryQueries
{
    Task<List<Lexeme>> WordsAsync(
        string term,
        bool vietnamese,
        byte? level,
        string? part,
        long? affix,
        string? family,
        CancellationToken ct
    );
    Task<List<Affix>> AffixesAsync(CancellationToken ct);
}
