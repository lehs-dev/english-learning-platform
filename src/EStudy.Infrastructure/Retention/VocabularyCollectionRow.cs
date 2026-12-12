namespace EStudy.Infrastructure.Retention;

internal sealed record VocabularyCollectionRow(
    Guid Id,
    string Slug,
    string Title,
    bool IsPublished
);
