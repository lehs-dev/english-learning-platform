using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

internal static class LexiconText
{
    internal static string Require(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
            throw new DomainException(
                "lexicon.invalid_text",
                $"Expected 1 to {maxLength} characters."
            );
        return value.Trim();
    }

    internal static string? Optional(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : Require(value, maxLength);
}
