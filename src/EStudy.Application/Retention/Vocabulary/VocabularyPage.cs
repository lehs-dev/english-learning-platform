namespace EStudy.Application.Retention;

public sealed record VocabularyPage<T>(
    Guid AccountId,
    IReadOnlyList<T> Items,
    bool HasMore
);
