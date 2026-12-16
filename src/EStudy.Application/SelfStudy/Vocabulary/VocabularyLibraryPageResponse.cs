using EStudy.Application.SelfStudy.Catalog;

namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed record VocabularyLibraryPageResponse(
    int Total,
    int BankTotal,
    int Count,
    int Page,
    int Pages,
    IReadOnlyList<VocabularyWord> Items,
    IReadOnlyList<VocabularyWord> Suggestions
);
