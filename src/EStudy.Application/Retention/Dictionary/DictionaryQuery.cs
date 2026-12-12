using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public static class DictionaryQuery
{
    public const int MaxLength = 200;
    public const int MaxLimit = 50;

    public static string Normalize(string? query)
    {
        if (
            string.IsNullOrWhiteSpace(query)
            || query.Length > MaxLength
            || query.Any(char.IsControl)
        )
            throw Invalid();
        try
        {
            return VocabularyEntry.NormalizeTerm(query);
        }
        catch (DomainException)
        {
            throw Invalid();
        }
    }

    private static UseCaseException Invalid() =>
        new(
            400,
            "dictionary.invalid_query",
            "Enter a supported word or phrase (1–200 characters)."
        );
}
