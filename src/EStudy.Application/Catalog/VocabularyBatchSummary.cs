namespace EStudy.Application.Catalog;

public sealed record VocabularyBatchSummary(
    long Id,
    string Collection,
    int TotalRows,
    int PendingRows
);
