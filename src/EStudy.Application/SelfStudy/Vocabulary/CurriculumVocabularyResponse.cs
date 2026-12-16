using EStudy.Application.Retention;

namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed record CurriculumVocabularyResponse(
    string Id,
    string Title,
    string Level,
    IReadOnlyList<VocabularyEntryDto> Words
);
