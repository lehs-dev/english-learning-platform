namespace EStudy.Application.Retention;

public sealed record VocabularyCollectionDetail(
    Guid AccountId,
    VocabularyCollectionSummaryDto Collection,
    IReadOnlyList<VocabularyGroupDto> Groups
);
