namespace EStudy.Application.Retention;

public sealed record BankItemDto(
    LearnerVocabularyDto Item,
    VocabularyEntryDto? Entry
);
