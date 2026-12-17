using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

internal static class CatalogRules
{
    internal static string Required(string text, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > maxLength)
            throw new DomainException(
                "catalog.invalid_text",
                $"{field} must contain 1 to {maxLength} characters."
            );
        return text.Trim();
    }

    internal static string? Optional(
        string? text,
        int maxLength,
        string field
    ) =>
        string.IsNullOrWhiteSpace(text)
            ? null
            : Required(text, maxLength, field);

    internal static void RequireAuthor(Guid author, DateTime utc)
    {
        if (author == Guid.Empty || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "catalog.invalid_author",
                "An author and UTC timestamp are required."
            );
    }
}
