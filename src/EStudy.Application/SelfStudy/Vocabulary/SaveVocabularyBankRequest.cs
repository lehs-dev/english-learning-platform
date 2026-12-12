namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed record SaveVocabularyBankRequest(
    string[]? Saved,
    SavedVocabularySet[]? CustomSets,
    string[]? DictionaryHistory
);
