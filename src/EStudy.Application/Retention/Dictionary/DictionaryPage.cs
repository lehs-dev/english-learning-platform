namespace EStudy.Application.Retention;

public sealed record DictionaryPage(
    Guid AccountId,
    IReadOnlyList<DictionarySenseDto> Items,
    bool HasMore
);
