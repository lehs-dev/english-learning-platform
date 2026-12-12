namespace EStudy.Application.Retention;

public sealed record VocabularyCollectionDetailDto(
    VocabularyCollectionSummaryDto Collection,
    IReadOnlyList<VocabularyGroupDto> Groups
);
