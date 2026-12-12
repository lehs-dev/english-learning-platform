using EStudy.Domain.Content;

namespace EStudy.Application.Retention;

public sealed record VocabularyCollectionFilter(
    ProficiencyLevel? Level,
    string? TopicSlug,
    string? Search
);
