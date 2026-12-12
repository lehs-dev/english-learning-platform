namespace EStudy.Application.Retention;

public sealed record VocabularyCollectionSummaryDto(
    Guid Id,
    string Slug,
    string Title
);
