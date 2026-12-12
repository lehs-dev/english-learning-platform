namespace EStudy.Application.Retention;

public sealed record DueVocabularyPage(
    Guid AccountId,
    IReadOnlyList<DueVocabularyItem> Items,
    int Total,
    int Page,
    int PageSize
);
