using EStudy.Application.Retention;

namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record CurriculumVocabulary(
    string Id,
    string Title,
    string Level,
    IReadOnlyList<VocabularyEntryDto> Words
);
