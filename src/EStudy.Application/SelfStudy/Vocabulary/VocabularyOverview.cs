namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed record VocabularyOverview(
    int Total,
    VocabularyCount Core,
    VocabularyCount Advanced,
    Dictionary<string, VocabularyCount> Levels,
    Dictionary<string, VocabularyCount> Topics
);
